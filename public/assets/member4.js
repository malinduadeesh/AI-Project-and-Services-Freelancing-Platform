(() => {
    const dialog = document.querySelector('#resolution-dialog');
    const note = document.querySelector('#resolution-note');
    const caseNumber = document.querySelector('#dialog-case-number');
    const confirmButton = document.querySelector('#confirm-resolution');
    let selectedRow = null;

    document.querySelectorAll('.resolve-button').forEach((button) => {
        button.addEventListener('click', () => {
            selectedRow = button.closest('.dispute-row');
            caseNumber.textContent = `#${button.dataset.case}`;
            note.value = '';
            dialog.showModal();
            note.focus();
        });
    });

    confirmButton?.addEventListener('click', () => {
        const resolution = note.value.trim();
        if (!resolution) {
            note.setCustomValidity('Add a short resolution note before confirming.');
            note.reportValidity();
            note.addEventListener('input', () => note.setCustomValidity(''), { once: true });
            return;
        }

        // This is a visual prototype only. Member 5 will connect this action to storage.
        if (selectedRow) {
            const status = selectedRow.querySelector('.status');
            status.textContent = 'Resolved';
            status.className = 'status status-resolved';
            const actionCell = selectedRow.querySelector('.resolve-button')?.parentElement;
            if (actionCell) actionCell.innerHTML = '<span class="resolved-label">Resolved</span>';
        }
        dialog.close();
    });
})();
