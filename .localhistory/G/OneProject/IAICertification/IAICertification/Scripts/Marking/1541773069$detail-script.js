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
        if ($('select[name="CertificationId"]').val() == null || $('select[name="CertificationId"]').val() == undefined || $('select[name="CertificationId"]').val() == "")
            return;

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

        $('select[name="CourseId"]').change();
    });

    $('select[name="CourseId"]').on('change', function () {
        if ($('select[name="CourseId"]').val() == null || $('select[name="CourseId"]').val() == undefined || $('select[name="CourseId"]').val() == "")
            return;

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

        $('select[name="PeriodId"]').change();
    });

    $('select[name="PeriodId"]').on('change', function () {
        if ($('select[name="PeriodId"]').val() == null || $('select[name="PeriodId"]').val() == undefined || $('select[name="PeriodId"]').val() == "")
            return;

        var formData = new FormData();
        formData.set('Certification', $('select[name="CertificationId"]').val() || 0);
        formData.set('Course', $('select[name="CourseId"]').val() || 0);
        formData.set('Period', $('select[name="PeriodId"]').val() || 0);
        formData.set('ExamDate', "0");

        var name = $(this).attr('name').trim();

        refreshDropDown({
            url: '/Marking/GetExamDateByMarking',
            data: formData,
            type: 'post'
        }, $('select[name="ExamDate"]')[0], "Pilih Tanggal Ujian");

        $('select[name="ExamDate"]').change();
    });

    $('select[name="ExamDate"]').on('change', function () {
        if ($('select[name="ExamDate"]').val() == null || $('select[name="ExamDate"]').val() == undefined || $('select[name="ExamDate"]').val() == "")
            return;

        var formData = new FormData();
        formData.set('Certification', $('select[name="CertificationId"]').val() || 0);
        formData.set('Course', $('select[name="CourseId"]').val() || 0);
        formData.set('Period', $('select[name="PeriodId"]').val() || 0);
        formData.set('ExamDate', $('select[name="ExamDate"]').val() || "0");

        var name = $(this).attr('name').trim();

        refreshDropDown({
            url: '/Marking/GetExamTimeByMarking',
            data: formData,
            type: 'post'
        }, $('select[name="StartTime"]')[0], "Pilih Waktu Ujian");
    });

    $('select[name="CertificationId"]').val($('select[name="CertificationId"]').attr('value'));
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