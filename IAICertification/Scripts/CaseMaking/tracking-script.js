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

    $('button[name="btn-case-making"]').on('click', function () {
        var formData = new FormData();
        formData.set("id", $(this).attr('data-id'));
        formData.set("type", "casemaking");

        submit({}, {
            url: '/CaseMaking/Email',
            data: formData,
            type: 'post'
        });
    })


    $('button[name="btn-case-review"]').on('click', function () {
        var formData = new FormData();
        formData.set("id", $(this).attr('data-id'));
        formData.set("type", "casereview");

        submit({}, {
            url: '/CaseMaking/Email',
            data: formData,
            type: 'post'
        });
    });

    $('#CertificationId').on('change', function () {
        var formData = new FormData();
        formData.set('id', $(this).val());

        refreshDropDown({
            url: '/Certification/GetCoursesAdmin',
            data: formData,
            type: 'post'
        }, $('#CourseId')[0], 'Semua');
    });
    $('#CertificationId').change();
});