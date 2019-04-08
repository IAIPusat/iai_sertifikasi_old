$(document).ready(function () {
    $('.btn-print').on('click', function () {
        $(this).hide();

        window.print();
    });
});