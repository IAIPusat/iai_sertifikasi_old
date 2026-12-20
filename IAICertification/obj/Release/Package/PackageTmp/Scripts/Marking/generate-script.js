$(document).ready(function () {
    $('select[name="CertificationId"]').on('change', function () {
        var formData = new FormData();
        formData.set("id", $(this).val() || 0);

        refreshDropDown({
            url: '/ExamSchedule/GetCourses',
            data: formData
        }, $(this).parents('form').find('select[name="CourseId"]')[0], "Pilih Subjek Ujian");

        formData.set("courseId", $(this).parents('form').find('select[name="CourseId"]').val() || 0);
        refreshDropDown({
            url: '/ExamSchedule/GetPeriods',
            data: formData
        }, $(this).parents('form').find('select[name="PeriodId"]')[0], "Pilih Periode");


        formData.set("periodId", $(this).parents('form').find('select[name="PeriodId"]').val() || 0);
        refreshDropDown({
            url: '/ExamSchedule/GetExamDates',
            data: formData
        }, $(this).parents('form').find('select[name="ExamDate"]')[0], "Pilih Tanggal Ujian");
    });

    $('select[name="CourseId"]').on('change', function () {
        var formData = new FormData();
        formData.set("id", $(this).parents('form').find('select[name="CertificationId"]').val() || 0);
        
        formData.set("courseId", $(this).val() || 0);
        refreshDropDown({
            url: '/ExamSchedule/GetPeriods',
            data: formData
        }, $(this).parents('form').find('select[name="PeriodId"]')[0], "Pilih Periode");

        formData.set("periodId", $(this).parents('form').find('select[name="PeriodId"]').val() || 0);
        refreshDropDown({
            url: '/ExamSchedule/GetExamDates',
            data: formData
        }, $(this).parents('form').find('select[name="ExamDate"]')[0], "Pilih Tanggal Ujian");
    });

    $('select[name="PeriodId"]').on('change', function () {
        var formData = new FormData();
        formData.set("id", $(this).parents('form').find('select[name="CertificationId"]').val() || 0);
        formData.set("courseId", $(this).parents('form').find('select[name="CourseId"]').val() || 0)

        formData.set("periodId", $(this).val() || 0);
        refreshDropDown({
            url: '/ExamSchedule/GetExamDates',
            data: formData
        }, $(this).parents('form').find('select[name="ExamDate"]')[0], "Pilih Tanggal Ujian");
    });

    $('form').on('submit', function (e) {
        e.preventDefault();

        var errors = validate(this, {
            CertificationId: 'selected',
            CourseId: 'selected',
            PeriodId: 'selected',
            ExamDate: 'selected',
            Deadline: 'required'
        });

        setErrorMsg(this, errors);

        if (Object.keys(errors).length > 0) return;

        var formData = new FormData(this);

        submit({}, {
            url: '/Marking/SubmitGenerate',
            type: 'post',
            data: formData,
            confirm: true
        });
    });

    $('form [btn-type="search"]').on('click', function () {
        var formData = new FormData($(this).parents('form')[0]);

        submit({}, {
            url: '/Marking/Generate',
            type: 'post',
            data: formData
        });
    });

    $('.btn-modal').on('click', function () {
        var count = 0;

        $('table[name="deadlineTable"]').DataTable().rows().every(function (index) {
            var value = $(this.node()).find('input[type="checkbox"]');

            if (value.is(':checked'))
                count++;
        });

        if (count <= 0)
            swal('Error', "Jadwal ujian harus dipilih", 'error');
        else
            $('#modalDeadline').modal('show');
    });

    $('.modal [btn-type="save"]').on('click', function () {
        var errors = validate($(this).parents('.modal')[0], {
            Deadline: 'required'
        });

        setErrorMsg($(this).parents('.modal')[0], errors);

        if (Object.keys(errors).length > 0) return;

        var formData = new FormData();

        formData.set("Deadline", $(this).parents('.modal').find('input[name="Deadline"]').val());

        var count = 0;
        $('table[name="deadlineTable"]').DataTable().rows().every(function (index) {
            var value = $(this.node()).find('input[type="checkbox"]');

            if (value.is(':checked')) {
                formData.set("ExamSchedules[" + count + "].Id", $(value).attr('examid'));
                count++;
            }
        });

        submit({}, {
            url: '/Marking/SubmitGenerate',
            type: 'post',
            data: formData,
            confirm: true
        });
    });

    $('.date input').datepicker({
        format: 'dd MM yyyy',
        startDate: new Date()
    });
});