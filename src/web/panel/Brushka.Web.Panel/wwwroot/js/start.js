// ADR-0032, Lost session and unavailable service.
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

// Not Blazor.start().catch(): that promise can stay pending (ADR-0032).
window.addEventListener('unhandledrejection', showError);

if (typeof Blazor === 'undefined') {
    showError();
} else {
    Blazor.start().then(() => window.removeEventListener('unhandledrejection', showError));
}
