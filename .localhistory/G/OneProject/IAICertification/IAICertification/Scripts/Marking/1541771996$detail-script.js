$(document).ready(function () {
    function drawCallback(settings, dataTable, columns) {
        var api = dataTable.api();
        var rows = api.rows({ page: 'current' }).nodes();
        var count = 0;

        $.each(columns, function (index, value) {
            var first = null;

            api.column(value, { page: 'current' }).data().each(function (group, i) {
                var curr = $($(rows).eq(i).first().children()[value]);
                curr.css('display', '');

                if (first == null || first.html().trim() != group) {
                    if (first != null)
                        first.attr('rowspan', count);

                    first = $($(rows).eq(i).first().children()[value]);
                    count = 1;
                }
                else {
                    curr.css('display', 'none');
                    count++;
                }

                if (i == $(rows).length - 1)
                    first.attr('rowspan', count);
            });
        });
    }

    var columns = [0, 1, 2, 5];
    var order = [];
    $.each(columns, function (index, value) {
        order.push([value, 'asc']);
    });

    $('table').DataTable({
        stateSave: false,
        autoWidth: false,
        order: order,
        destroy: true,
        drawCallback: function (settings) {
            drawCallback(settings, this, columns);
        }
    });

    $('select[name="CertificationId"]').on('change', function () {
        var formData = new FormData();
        formData.set('Certification', $('select[name="CertificationId"]').val() || 0);
        formData.set('Course', 0);
        formData.set('Period', 0);
        formData.set('ExamDate', "0");

        var name = $(this).attr('name').trim();
        
        refreshDropDown({
            url: '/Marking/GetCourseByMarking',
            data: formData,
            type: 'post'
        }, $('select[name="CourseId"]')[0], "Pilih Subjek Ujian");
    });

    $('select[name="CourseId"]').on('change', function () {
        var formData = new FormData();
        formData.set('Certification', $('select[name="CertificationId"]').val() || 0);
        formData.set('Course', $('select[name="CourseId"]').val() || 0);
        formData.set('Period', 0);
        formData.set('ExamDate', "0");

        var name = $(this).attr('name').trim();
        
        refreshDropDown({
            url: '/Marking/GetPeriodByMarking',
            data: formData,
            type: 'post'
        }, $('select[name="PeriodId"]')[0], "Pilih Periode");
    });

    $('select[name="CertificationId"], select[name="CourseId"], select[name="PeriodId"], select[name="ExamDate"]').on('change', function () {
        var formData = new FormData();
        formData.set('Certification', $('select[name="CertificationId"]').val() || 0);
        formData.set('Course', $('select[name="CourseId"]').val() || 0);
        formData.set('Period', $('select[name="PeriodId"]').val() || 0);
        formData.set('ExamDate', $('select[name="ExamDate"]').val() || "0");

        var name = $(this).attr('name').trim();

        if (name != 'CourseId') {
            refreshDropDown({
                url: '/Marking/GetCourseByMarking',
                data: formData,
                type: 'post'
            }, $('select[name="CourseId"]')[0], "Pilih Subjek Ujian");
        }

        if (name != 'PeriodId') {
            refreshDropDown({
                url: '/Marking/GetPeriodByMarking',
                data: formData,
                type: 'post'
            }, $('select[name="PeriodId"]')[0], "Pilih Periode");
        }

        if (name != 'ExamDate') {
            refreshDropDown({
                url: '/Marking/GetExamDateByMarking',
                data: formData,
                type: 'post'
            }, $('select[name="ExamDate"]')[0], "Pilih Tanggal Ujian");
        }

        if (name != 'StartTime') {
            refreshDropDown({
                url: '/Marking/GetExamTimeByMarking',
                data: formData,
                type: 'post'
            }, $('select[name="StartTime"]')[0], "Pilih Waktu Ujian");
        }
    });

    $('select[name="CertificationId"], select[name="CourseId"], select[name="PeriodId"], select[name="ExamDate"]').on('change', function () {
        var formData = new FormData();
        formData.set('Certification', $('select[name="CertificationId"]').val() || 0);
        formData.set('Course', $('select[name="CourseId"]').val() || 0);
        formData.set('Period', $('select[name="PeriodId"]').val() || 0);
        formData.set('ExamDate', $('select[name="ExamDate"]').val() || "0");

        var name = $(this).attr('name').trim();

        if (name != 'CourseId') {
            refreshDropDown({
                url: '/Marking/GetCourseByMarking',
                data: formData,
                type: 'post'
            }, $('select[name="CourseId"]')[0], "Pilih Subjek Ujian");
        }

        if (name != 'PeriodId') {
            refreshDropDown({
                url: '/Marking/GetPeriodByMarking',
                data: formData,
                type: 'post'
            }, $('select[name="PeriodId"]')[0], "Pilih Periode");
        }

        if (name != 'ExamDate') {
            refreshDropDown({
                url: '/Marking/GetExamDateByMarking',
                data: formData,
                type: 'post'
            }, $('select[name="ExamDate"]')[0], "Pilih Tanggal Ujian");
        }

        if (name != 'StartTime') {
            refreshDropDown({
                url: '/Marking/GetExamTimeByMarking',
                data: formData,
                type: 'post'
            }, $('select[name="StartTime"]')[0], "Pilih Waktu Ujian");
        }
    });

    $('select[name="CertificationId"]').change();

    $('.btn-search').on('click', function (e) {
        var errors = validate($('form')[0], {
            'CertificationId': 'selected',
            'CourseId': 'selected',
            'PeriodId': 'selected',
            'ExamDate': 'selected',
            'StartTime': 'selected'
        });

        setErrorMsg($('form')[0], errors);

        if (Object.keys(errors).length <= 0)
            $('form').submit();
    });
});