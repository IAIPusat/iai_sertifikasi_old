$(document).ready(function () {
    $('.date input').datepicker({
        format: 'dd MM yyyy',
        startDate: new Date()
    });

    formSubmit('Create');
});