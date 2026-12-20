$(document).ready(function () {
    $('table').DataTable({
        stateSave: false,
        autoWidth: false,
        destroy: true,
        paging: false,
        searching: false,
        info: false
    });

    $('.time').datetimepicker({
        format: 'HH:mm'
    });

    $('.date input').datepicker({
        format: 'dd MM yyyy'
    });
	
    function download(filename, hideCols) {

        var table = $('table').parent();
        table.find('table').attr('border', '1');

        var tr = table.find('table');
        var all = [];

        // Print Table Row on Header
        var text = "";
        $.each(table.find('table th'), function (i, v) {
            if (i != 0) {
                text += '" ' + v.innerText.trim().split('<div>').join('').split('</div>').join('\n').split('<span>').join('')
                    .split('</span>').join('\n').split('<br>').join('').split('  ').join('')
                    .split('\n\n').join('\n') + ' "';
                if (table.find('table th').last()[0] != v) text += ',';
            }
        });
        all.push(text);

        var check = 0;

        tr.DataTable().rows().every(function (index) {
            var item = $(this.node());
            var checkbox = item.find('input[type="checkbox"]');

            if (checkbox.is(':checked')) {
                check = 1;
                text = "";
                $.each(item.children(), function (i, v) {
                    if (i != 0) {
                        text += '" ' + v.innerText.trim().split('<div>').join('').split('</div>').join('\n').split('<span>').join('')
                            .split('</span>').join('\n').split('<br>').join('').split('  ').join('')
                            .split('\n\n').join('\n') + ' "';

                        if (item.children().last()[0] != v) text += ',';
                    }
                });

                all.push(text);
            }
        });

        all = all.join('\n');

        if (check == 1) {

            var formData = new FormData();
            formData.set("data", all);
            formData.set("title", filename);

            submit({}, {
                url: '/File/ExportToExcelAdmin',
                data: formData,
                type: 'post',
                success: function (response) {
                    var a = '<a id="link-download" download="' + filename + '.xlsx" href="' + response + '"></a>'
                    $('body').append(a);

                    $('body').find('a#link-download')[0].click();
                    $('body').find('a#link-download').remove();
                }
            });
        } else if (check == 0) {
            all = [];

            // Print Table Row on Header
            var text = "";
            $.each(table.find('table th'), function (i, v) {
                if (i != 0) {
                    text += '" ' + v.innerText.trim().split('<div>').join('').split('</div>').join('\n').split('<span>').join('')
                        .split('</span>').join('\n').split('<br>').join('').split('  ').join('')
                        .split('\n\n').join('\n') + ' "';
                    if (table.find('table th').last()[0] != v) text += ',';
                }
            });
            all.push(text);

            tr.DataTable().rows().every(function (index) {
                var item = $(this.node());
                var checkbox = item.find('input[type="checkbox"]');

                if (checkbox) {

                    text = "";
                    $.each(item.children(), function (i, v) {
                        if (i != 0) {
                            text += '" ' + v.innerText.trim().split('<div>').join('').split('</div>').join('\n').split('<span>').join('')
                                .split('</span>').join('\n').split('<br>').join('').split('  ').join('')
                                .split('\n\n').join('\n') + ' "';

                            if (item.children().last()[0] != v) text += ',';
                        }
                    });

                    all.push(text);
                }
            });

            all = all.join('\n');

            var formData = new FormData();
            formData.set("data", all);
            formData.set("title", filename);

            submit({}, {
                url: '/File/ExportToExcelAdmin',
                data: formData,
                type: 'post',
                success: function (response) {
                    var a = '<a id="link-download" download="' + filename + '.xlsx" href="' + response + '"></a>'
                    $('body').append(a);

                    $('body').find('a#link-download')[0].click();
                    $('body').find('a#link-download').remove();
                }
            });

        }

        //var fileType = "text/csv";

        //var blobData = new Blob([all], {
        //    type: fileType
        //});

        //saveAs(blobData, filename);
    }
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

    $('.btn-download').on('click', function () {
        download('score-approval-report', []);
    })

    $('.u-next-toggle-btn').click(function (e) {
        var div = $(this).parents('.u-next-toggle');
        if (div.length > 0) {
            var checkbox = div.find('input[type="checkbox"]:checked').not('input[name="select-all"]');

            div.next().find('div[class="form-group"]').show();

            if (checkbox.length > 1) {
                div.next().find('div[class="form-group"]').hide();
                div.next().find('div[class="form-group u-multiple"]').show();
            } else if (checkbox.length == 1) {
                var tr = checkbox.parents('tr');
                var examMemberId = tr.children('td').get(1).innerHTML;
                var memberId = tr.children('td').get(2).innerHTML;
                var memberName = tr.children('td').get(3).innerHTML;
                var status = tr.children('td').get(11).innerHTML;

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
            url: '/ExamScore/Approval',
            data: formData,
            type: 'post',
            confirm: true
        });
    });

    $('#CertificationId').on('change', function () {
        var formData = new FormData();
        formData.set("id", $(this).val());

        refreshDropDown({
            url: '/Period/GetByCertification',
            data: formData
        }, $(this).parents('form').find('select[name="PeriodId"]')[0], "Semua");
		
		refreshDropDown({	
            url: '/Certification/GetCoursesAdmin',	
            data: formData	
        }, $(this).parents('form').find('select[name="CourseId"]')[0], "Semua");
    });
    $('#CertificationId').change();
});