# Panel host image (Brushka.Web.Host with the web panel).
# Build from the repository root: docker buildx build -f deploy/docker/web.Dockerfile .
# Base images are pinned by multi-arch index digest; the tag is named in the comment above each FROM.

# mcr.microsoft.com/dotnet/sdk:11.0
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:11.0@sha256:df45bb838cf806ad4436aac1bf2246187824dd6b87c7c6d08b35238a33a57112 AS build
WORKDIR /source
COPY src/.editorconfig src/global.json src/nuget.config src/Directory.Build.props src/Directory.Packages.props src/
COPY src/web/ src/web/
COPY src/shared/ src/shared/
WORKDIR /source/src
# The commit that the built assemblies name. .git is not in the build context.
ARG SOURCE_COMMIT=
# No -a: the output has no native files, so one build serves every architecture.
RUN --mount=type=cache,target=/root/.nuget/packages \
    dotnet publish web/host/Brushka.Web.Host/Brushka.Web.Host.csproj \
    -c Release --no-self-contained -p:UseAppHost=false -p:SourceRevisionId=$SOURCE_COMMIT -o /app
RUN mkdir /session-keys

# mcr.microsoft.com/dotnet/aspnet:11.0-resolute-chiseled-extra
FROM mcr.microsoft.com/dotnet/aspnet:11.0-resolute-chiseled-extra@sha256:7155f29d8f7a7e45497d1b47ff8ea880919f1a8879d02368cd63bec71ef8d5f0
WORKDIR /app
COPY --from=build /app .
# A new Docker volume takes over the owner of this folder. Without it the volume belongs to root and the host cannot
# store its session keys.
COPY --from=build --chown=$APP_UID:$APP_UID /session-keys /home/app/.aspnet/DataProtection-Keys
USER $APP_UID
ENTRYPOINT ["dotnet", "Brushka.Web.Host.dll"]
