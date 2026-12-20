$(document).ready(function (e) {

    $('table').DataTable({
        stateSave: false,
        autoWidth: false,
        destroy: true,
        paging: false,
        searching: false,
        info: false
    });
	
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
                var examMemberId = tr.children('td').get(2).innerHTML;
                var memberId = tr.children('td').get(3).innerHTML;
                var memberName = tr.children('td').get(4).innerHTML;
                var status = tr.children('td').get(6).innerHTML;

                div.next().find('input[name="ExamMemberId"]').val(examMemberId);
                div.next().find('input[name="MemberId"]').val(memberId);
                div.next().find('input[name="MemberName"]').val(memberName);

                //var statusId = div.next().find('select[name="Status"] option').filter(function () {
                //    return $(this).html() == status;
                //}).val();
                //div.next().find('select[name="Status"]').val(statusId);
            }

            if (checkbox.length > 0)
                div.next().fadeIn(200);
            else
                swal('Salah', "Dokumen harus dipilih", 'error');
        }
    });

    $('input[type="checkbox"]').on('ifChanged', function () {
        $(this).parents('.u-next-toggle').next().fadeOut(200);
    })

    $('form[name="approval"]').on('submit', function (e) {
        e.preventDefault();

        var errors = validate(this, {
            Status: 'selected'
        });

        setErrorMsg(this, errors);

        if (Object.keys(errors).length > 0) return;

        var table = $('table');
		
	table.DataTable({
            stateSave: true
        });
		
        var formData = new FormData(this);
        table.DataTable().rows().every(function (index) {
            var node = $(this.node());

            formData.set("Ids[" + index + "].Key", node.find('input[type="hidden"]').val());
            formData.set("Ids[" + index + "].Value", node.find('input[type="checkbox"]').is(':checked'));
        });

        submit(errors, {
            url: '/Document/Verification',
            data: formData,
            type: 'post',
            confirm: true
        });
    });
});