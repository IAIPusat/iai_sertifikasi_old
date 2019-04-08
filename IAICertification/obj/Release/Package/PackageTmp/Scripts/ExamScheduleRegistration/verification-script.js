$(document).ready(function () {
    var tables = $('.table');
    tables.parent().css('overflow-x', 'scroll');
    tables.parent().css('padding', '0');

    tables.parent().parent().css('margin', '0');

    $('.u-next-toggle-btn').click(function (e) {
        var div = $(this).parents('.u-next-toggle');
        if (div.length > 0) {
            var checkbox = div.find('input[type="checkbox"]:checked').not('input[name="select-all"]');

            div.next().find('div[class="form-group"]').show();

            if (checkbox.length > 1) {
                div.next().find('div[class="form-group"]').hide();
                div.next().find('div[class="form-group u-multiple"]').show();
            }
            else if (checkbox.length == 1) {
                var tr = checkbox.parents('tr');
                var examMemberId = tr.children('td').get(1).innerHTML;
                var memberId = tr.children('td').get(2).innerHTML;
                var memberName = tr.children('td').get(3).innerHTML;
                var status = tr.children('td').get(10).innerHTML;

                div.next().find('input[name="ExamMemberId"]').val(examMemberId);
                div.next().find('input[name="MemberId"]').val(memberId);
                div.next().find('input[name="MemberName"]').val(memberName);
            }

            if (checkbox.length > 0)
                div.next().fadeIn(200);
            else
                swal('Salah', "Registrasi ujian harus dipilih", 'error');
        }
    });

    $('input[type="checkbox"]').on('ifChanged', function () {
        $(this).parents('.u-next-toggle').next().fadeOut(200);
    });

    $('form[name="approval"]').on('submit', function (e) {
        e.preventDefault();

        var errors = validate(this, {
            Status: 'selected'
        });

        setErrorMsg(this, errors);

        if (Object.keys(errors).length > 0) return;

        var table = $('table');
        var formData = new FormData(this);
        table.DataTable().rows().every(function (index) {
            var node = $(this.node());

            formData.set("Ids[" + index + "].Key", node.find('input[type="hidden"]').val());
            formData.set("Ids[" + index + "].Value", node.find('input[type="checkbox"]').is(':checked'));
        });

        submit(errors, {
            url: '/ExamScheduleRegistration/Verification',
            data: formData,
            type: 'post',
            confirm: true
        });
    });

    $('#CertificationId').on('change', function () {
        var formData = new FormData();
        formData.set("id", $(this).val());

        refreshDropDown({
            url: '/Certification/GetCourses',
            data: formData
        }, $(this).parents('form').find('select[name="CourseId"]')[0], "Semua");

        refreshDropDown({
            url: '/Period/GetByCertification',
            data: formData
        }, $(this).parents('form').find('select[name="PeriodId"]')[0], "Semua");
    });
    $('#CertificationId').change();
});