using Brushka.Windows.Application.Credentials;
using Brushka.Windows.Application.Data;
using Mediator;

namespace Brushka.Windows.Application.Pairing.DeleteFamilyData;

public sealed class DeleteFamilyDataHandler : ICommandHandler<DeleteFamilyDataCommand, int>
{
    private readonly IFamilyDataRemoval _familyData;
    private readonly IDeviceCredentials _credentials;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteFamilyDataHandler(
        IFamilyDataRemoval familyData,
        IDeviceCredentials credentials,
        IUnitOfWork unitOfWork
    )
    {
        _familyData = familyData;
        _credentials = credentials;
        _unitOfWork = unitOfWork;
    }

    public async ValueTask<int> Handle(DeleteFamilyDataCommand command, CancellationToken cancellationToken)
    {
        await _familyData.Remove(cancellationToken);
        await _credentials.Delete(cancellationToken);
        return await _unitOfWork.SaveChanges(cancellationToken);
    }
}
