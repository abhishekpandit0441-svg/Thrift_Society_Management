
    function numberToWordsIndian(num) {

        const ones = ['', 'One', 'Two', 'Three', 'Four', 'Five', 'Six', 'Seven',
            'Eight', 'Nine', 'Ten', 'Eleven', 'Twelve', 'Thirteen',
            'Fourteen', 'Fifteen', 'Sixteen', 'Seventeen', 'Eighteen', 'Nineteen'];

        const tens = ['', '', 'Twenty', 'Thirty', 'Forty', 'Fifty',
            'Sixty', 'Seventy', 'Eighty', 'Ninety'];

        function twoDigits(n) {
            return n < 20
                ? ones[n]
                : tens[Math.floor(n / 10)] + (n % 10 ? ' ' + ones[n % 10] : '');
        }

        function threeDigits(n) {
            let str = '';
            if (Math.floor(n / 100)) {
                str += ones[Math.floor(n / 100)] + ' Hundred ';
                n %= 100;
            }
            if (n) str += twoDigits(n);
            return str.trim();
        }

        let number = Math.floor(num);
        let result = '';

        const crore = Math.floor(number / 10000000);
        number %= 10000000;

        const lakh = Math.floor(number / 100000);
        number %= 100000;

        const thousand = Math.floor(number / 1000);
        number %= 1000;

        if (crore) result += twoDigits(crore) + ' Crore ';
        if (lakh) result += twoDigits(lakh) + ' Lakh ';
        if (thousand) result += twoDigits(thousand) + ' Thousand ';
        if (number) result += threeDigits(number);

        return result.trim();
    }

   
    function updateAmountWords(input) {
        const targetId = input.dataset.amountTarget;
        const output = document.getElementById(targetId);
        if (!output) return;

        const value = parseInt(input.value.replace(/,/g, ''));

        if (isNaN(value) || value <= 0) {
            output.innerText = '';
            return;
        }

        output.innerText = numberToWordsIndian(value) + ' only';
    }

 
    function bindAmountToWords() {
        document.querySelectorAll('[data-amount-input]').forEach(input => {
            input.addEventListener('input', () => updateAmountWords(input));
        });
    }

    document.addEventListener('DOMContentLoaded', function () {
        bindAmountToWords();

        document.querySelectorAll('[data-amount-input]').forEach(input => {
            if (input.value) {
                updateAmountWords(input);
            }
        });
    });

    function autoFillLoanAmount(amount) {
        const input = document.getElementById("LoanAmount");
        if (!input) return;

        input.value = amount;
        updateAmountWords(input);
    }

