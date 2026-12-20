$(document).ready(function () {
    $('.date').datepicker({
        format: 'mm/dd/yyyy',
        startDate: new Date()
    });

    formSubmit('Create');
});