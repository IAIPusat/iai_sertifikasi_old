$(document).ready(function () {
    //var tables = $('.table').DataTable().destroy();
    //tables = $('.table').DataTable({
    //    stateSave: false,
    //    autoWidth: false,
    //    scrollX: true
    //});

    var tables = $('.table');
    tables.parent().css('overflow-x', 'scroll');
    tables.parent().css('padding', '0');

    tables.parent().parent().css('margin', '0');
    
    $('#CertificationId').on('change', function () {
        var formData = new FormData();
        formData.set('id', $(this).val());

        refreshDropDown({
            url: '/Certification/GetCourses',
            data: formData,
            type: 'post'
        }, $('#CourseId')[0], 'Semua');
    });
    $('#CertificationId').change();
});