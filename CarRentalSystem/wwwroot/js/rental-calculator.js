(function () {
    const startInput = document.getElementById('startDate');
    const endInput = document.getElementById('endDate');
    const feePreview = document.getElementById('feePreview');
    const feeAmount = document.getElementById('feeAmount');
    const dailyRateEl = document.getElementById('dailyRate');

    if (!startInput || !endInput || !dailyRateEl) return;

    const dailyRate = parseFloat(dailyRateEl.value) || 0;

    function updateFee() {
        const start = new Date(startInput.value);
        const end = new Date(endInput.value);

        if (startInput.value && endInput.value && end > start) {
            const days = Math.round((end - start) / (1000 * 60 * 60 * 24));
            const fee = days * dailyRate;
            feeAmount.textContent = 'NT$ ' + fee.toLocaleString('zh-TW') + '（' + days + ' 天）';
            feePreview.classList.remove('d-none');

            // Keep end date min = start + 1
            const minEnd = new Date(start);
            minEnd.setDate(minEnd.getDate() + 1);
            endInput.min = minEnd.toISOString().split('T')[0];
        } else {
            feePreview.classList.add('d-none');
        }
    }

    startInput.addEventListener('change', function () {
        // Reset end date if it's before start
        if (endInput.value && endInput.value <= startInput.value) {
            endInput.value = '';
        }
        updateFee();
    });

    endInput.addEventListener('change', updateFee);
})();
