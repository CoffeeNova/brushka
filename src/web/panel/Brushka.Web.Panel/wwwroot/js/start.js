// Blazor shows the error bar only for errors after its own files have loaded.
const errorBar = document.getElementById('blazor-error-ui');
const showError = () => {
    errorBar.style.display = 'block';
};

for (const link of errorBar.querySelectorAll('.reload')) {
    link.addEventListener('click', event => {
        event.preventDefault();
        location.reload();
    });
}

// Not Blazor.start().catch(): when dotnet.js cannot be loaded, that promise never settles, and only an inner one of
// Blazor is rejected.
window.addEventListener('unhandledrejection', showError);

if (typeof Blazor === 'undefined') {
    showError();
} else {
    Blazor.start().then(() => window.removeEventListener('unhandledrejection', showError));
}
