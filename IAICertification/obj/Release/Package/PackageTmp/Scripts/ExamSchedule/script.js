function formSubmit(type) {
    var tempStorage = {};

    $('.time').datetimepicker({
        format: 'HH:mm'
    });

    function checkbox() {
        $('table').each(function (index, value) {
            $(value).DataTable().rows().every(function () {
                var node = $(this.node());

                node.find('input[type="checkbox"]').iCheck('destroy');

                node.find('input[type="checkbox"]').iCheck({
                    checkboxClass: 'icheckbox_flat-red',
                    radioClass: 'iradio_flat-red',
                });

                node.find('.iCheck-helper').css('position', 'relative');
            });
        });
    }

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

    function setGroupDataTable() {
        if (type == 'Edit') {
            $.each($('table.group'), function (index, value) {
                $(value).DataTable().destroy();
                dataTable($(value));
            });
        }
    }

    function dataTable(table) {
        if (table.hasClass('group')) {
            var columns = table.attr('columns').split(",");
            var order = [];
            $.each(columns, function (index, value) {
                order.push([value, 'asc']);
            });

            table.DataTable({
                stateSave: false,
                autoWidth: false,
                destroy: true,
                drawCallback: function (settings) {
                    drawCallback(settings, this, columns);
                }
            });
        }
        else {
            table.DataTable({
                stateSave: false,
                autoWidth: false,
                destroy: true,
            });
        }
    }

    function saveInitData() {
        $.each($('.modal table'), function (index, value) {
            value = $(value);
            value.DataTable().destroy();
            value.find('input[type="checkbox"]').iCheck('destroy');

            tempStorage[value.attr('saveAs')] = value.find('tbody').html().trim();
        });
    }

    function resetModal(form, name) {
        var tab = form.find('table');
        var modal = $('#' + name + 'Modal table');

        modal.DataTable().destroy();
        modal.find('tbody').html(tempStorage[modal.attr('saveAs')]);

        tab.DataTable().rows().every(function () {
            var input = $(this.node()).find('input[type="hidden"][name="id"]').val();

            var tr = modal.find('input[type="hidden"][value="' + input + '"]').parents('tr');
            //var tr = modal.DataTable().find('input[type="hidden"][value="' + input + '"]');
            //console.log(tr.data(), tr[0], tr.toArray());
            //modal.DataTable().row(tr).remove().draw();
            tr.remove();
        });

        dataTable(modal);
        checkbox();
    }

    function getEndTime(input) {
        var form = input.parents('form');
        var val = input.val();
        var course = form.find('select[name="CourseId"]').val();

        if (course == "") {
            form.find('input[name="EndTime"]').val(val);
        }
        else {
            var formData = new FormData();
            formData.set('courseId', course);
            formData.set('start', val);

            submit({}, {
                url: '/ExamSchedule/GetEndTime',
                data: formData,
                type: 'post',
                success: function (response) {
                    form.find('input[name="EndTime"]').val(response);
                }
            });
        }
    }

    setGroupDataTable();
    saveInitData();

    $('.nav-tabs a').on('click', function () {
        $(this).parents('ul').find('li.active').removeClass('active');
        $(this).parent('li').addClass('active');

        var container = $(this).parents('form');
        container.find('.u-panel').not('.hidden').addClass('hidden');
        container.find('[name="' + $(this).attr('to') + '"]').removeClass('hidden');
    });

    $('.btn-modal').on('click', function () {
        var form = $(this).parents('.u-panel');
        var name = form.attr('name');

        $('#' + name + 'Modal').modal('show');
        resetModal(form, name);

        tempStorage['form'] = form;
    });

    $('input[name="StartTime"]').on('blur', function () {
        getEndTime($(this));
    });

    $('.modal [btn-type="save"]').on('click', function () {
        var tab = tempStorage['form'].find('table');
        var modal = $(this).parents('.modal').find('table');
        var name = modal.attr('saveAs');

        //$.each(modal.find('input[type="checkbox"]:checked'), function (index, value) {
        modal.DataTable().rows().every(function () {
            //var tr = $(value).parents('tr');
            var tr = $(this.node());
            if (tr.find('input[type="checkbox"]').is(':checked')) {

                var td = tr.children();

                if (name.toLowerCase() == "location") {
                    var td1 = td;
                    while (td1[2] == undefined) {
                        td1 = $(td1[1]).parents('tr').first().prev().children();
                    }

                    tab.DataTable().row.add([
                        $(td1[2]).text().trim(),
                        '<div class="col-lg-12" >' +
                        '<div class="col-lg-5">' +
                        '<input type="hidden" name="id" value="' + $(td[0]).find('input[type="hidden"]').val().trim() + '" /><span>' + $(td[1]).text().trim() + '</span>' +
                        '</div>' +
                        '<div class="col-lg-5">' +
                        '<button type="button" class="btn btn-primary" name="btn-invigilator">Tambah Pengawas</button>' +
                        '</div>' +
                        '<div class="col-lg-2"><i class="fa fa-trash"></i></div>' +
                        '</div >',
                        '<input type="checkbox" data-id="' + $(td[0]).find('input[type="hidden"]').val().trim() + '" class="form-control" checked="checked" />',
                        '',
                        ''
                    ]);
                }
                else if (name.toLowerCase() == "corrector") {
                    tab.DataTable().row.add([
                        '<input type="hidden" name="id" value="' + $(td[0]).find('input[type="hidden"]').val().trim() + '" /><span>' + $(td[2]).text().trim() + '</span>',
                        '<i class="fa fa-trash"></i>'
                    ]);
                }
                else {
                    var tr1 = tempStorage['invigilator-row'];
                    var td1 = tr1.children();

                    console.log(td1);
                    console.log(td1[3]);

                    if ($(td1[3]).text().trim() == '') {
                        $(td1[3]).html('<input type="hidden" name="UserId" value="' + $(td[0]).find('input[type="hidden"]').val().trim() + '" /><span>' + $(td[2]).text().trim() + '</span>');
                        $(td1[4]).html('<i class="fa fa-trash partial"></i>');
                    }
                    else {
                        tab.DataTable().row.add([
                            $(td1[0]).text().trim(),
                            $(td1[1]).html().trim(),
                            $(td1[2]).html().trim(),
                            '<input type="hidden" name="UserId" value="' + $(td[0]).find('input[type="hidden"]').val().trim() + '" /><span>' + $(td[2]).text().trim() + '</span>',
                            '<i class="fa fa-trash partial"></i>'
                        ]).draw();
                    }
                }
            }
        });

        tab.DataTable().destroy();
        dataTable(tab);

        if (name.toLowerCase() == "corrector" || name.toLowerCase() == "location")
            checkbox();
        $(this).parents('.modal').modal('hide');
    });

    //$('div[name="location"]').on('click', 'button[name="btn-invigilator"]', function () {
    //    $('#invigilatorModal').modal('show');
        
    //    var form = $(this).parents('.u-panel');
    //    var tab = form.find('table').find('input[type="hidden"][name="UserId"]');
    //    var modal = $('#invigilatorModal table');

    //    modal.DataTable().destroy();
    //    modal.find('tbody').html(tempStorage[modal.attr('saveAs')]);
    //    dataTable(modal);
    //    checkbox();

    //    $.each(tab, function (index, input) {
    //        var tr = modal.find('input[type="hidden"][value="' + input.value + '"]').parents('tr');
    //        modal.DataTable().row(tr).remove();
    //    });

    //    modal.DataTable().draw();

    //    tempStorage['form'] = form;
    //    tempStorage['invigilator-row'] = $(this).parents('tr');
    //});

    $('select[name="CertificationId"]').on('change', function () {
        var formData = new FormData();
        formData.set('id', $(this).val().trim());

        refreshDropDown({
            url: '/Certification/GetCoursesAdmin',
            data: formData
        }, $(this).parents('form').find('select[name="CourseId"]')[0], "Pilih Subjek Ujian");

        refreshDropDown({
            url: '/Period/GetByCertification',
            data: formData
        }, $(this).parents('form').find('select[name="PeriodId"]')[0], "Pilih Periode");

        $('table[name="correctorTable"]').DataTable().clear();
        $('table[name="correctorTable"]').DataTable().draw();

        $('table[name="locationTable"]').find('.fa-trash.partial').click();

        $('select[name="CourseId"]').val('');
        $('select[name="CourseId"]').change();
    });

    $('select[name="CourseId"]').on('change', function (e) {
        var form = $(this).parents('form');

        var table = form.find('div[name="fee"] table');
        table.DataTable().clear();
        table.DataTable().draw();

        var formData = new FormData();
        formData.set('id', $(this).val().trim());

        submit({}, {
            url: '/Cost/GetByCourse',
            data: formData,
            type: 'post',
            success: function (response) {
                var data = JSON.parse(response);

                $.each(data, function (index, value) {
                    table.DataTable().row.add([
                        value.Course.Name,
                        value.MembershipType.Name,
                        value.MembershipStatu.Name,
                        value.Amount
                    ]);
                });
                table.DataTable().draw();
            }
        });

        if (form.find('input[name="StartTime"]').val().trim() != "")
            getEndTime(form.find('input[name="StartTime"]'));
    });

    $('table').on('click', '.fa-trash', function () {
        var rowspan = $(this).parents('td').attr('rowspan') || 1;
        var table = $(this).parents('table');
        var tr = $(this).parents('tr');
        tr = $(tr[0]);
        var td = tr.children(); 

        if ($(this).hasClass('partial')) {
            var rowspan = $(td[1]).attr('rowspan');

            if (rowspan == undefined || rowspan > 1) {
                if (tr.is(':first-child')) {
                    var children = tr.children();
                    var nextChildren = tr.next().children();

                    $(nextChildren[0]).html($(children[0]).html());
                    $(nextChildren[1]).html($(children[1]).html());

                    var ischecked = $(children[2]).find('input[type="checkbox"]').is(':checked');
                    $(nextChildren[2]).html($(children[2]).html());
                    $(nextChildren[2]).find('input[type="checkbox"]').iCheck(ischecked ? 'check' : 'uncheck');
                }
                table.DataTable().row(tr).remove().draw();
            }
            else {
                $(td[3]).html('');
                $(td[4]).html('');
            }

            dataTable(table);
            checkbox();

            return;
        }
        
        for (var i = 0; i < rowspan; i++) {
            var temp = tr.next();

            table.DataTable().row(tr).remove().draw();
            tr = temp;
        }

        dataTable(table);
        checkbox();
    });

    $('.btn-search-corrector').on('click', function () {
        var formData = new FormData();
        formData.set('Id', $('select[name="CourseId"]').val());

        submit({}, {
            url: '/ExamSchedule/GetCorrector',
            data: formData,
            type: 'post',
            success: function (resp) {
                resp = JSON.parse(resp);

                var table = $('#correctorModal').find('table');
                var tempTable = $('.u-panel[name="corrector"]').find('table[name="correctorTable"]');
                tempTable.DataTable().destroy();
                
                table.DataTable().clear();
                $.each(resp, function (idx, val) {
                    if (tempTable.find('input[type="hidden"][value="' + val.Id + '"]').length <= 0) {
                        table.DataTable().row.add([
                            '<input type="hidden" name="' + val.Id + '" value="' + val.Id + '" /><input type="checkbox" name="select" />',
                            val.Id,
                            val.Username
                        ]);
                    }
                });
                table.DataTable().draw();

                dataTable(tempTable);

                checkbox();
            }
        });
    });

    $('div[name="location"]').on('click', 'button[name="btn-invigilator"]', function () {
        var form = $(this).parents('.u-panel');

        var formData = new FormData();
        formData.set('Id', $('select[name="CertificationId"]').val());

        submit({}, {
            url: '/ExamSchedule/GetInvigilator',
            data: formData,
            type: 'post',
            success: function (resp) {
                resp = JSON.parse(resp);

                var table = $('#invigilatorModal').find('table');
                var tempTable = $('.u-panel[name="location"]').find('table[name="locationTable"]');
                tempTable.DataTable().destroy();

                table.DataTable().clear();
                $.each(resp, function (idx, val) {
                    if (tempTable.find('input[type="hidden"][name="UserId"][value="' + val.Id + '"]').length <= 0) {
                        table.DataTable().row.add([
                            '<input type="hidden" name="' + val.Id + '" value="' + val.Id + '" /><input type="checkbox" name="select" />',
                            val.Id,
                            val.Username
                        ]);
                    }
                });
                table.DataTable().draw();

                dataTable(tempTable);

                checkbox();

                $('#invigilatorModal').modal('show');
            }
        });

        tempStorage['form'] = form;
        tempStorage['invigilator-row'] = $(this).parents('tr');
    });

    $('form').on('submit', function (e) {
        e.preventDefault();

        var form = $(this);
        var errors = validate(this, {
            CertificationId: 'selected',
            PeriodId: 'selected',
            CourseId: 'selected',
            ExamDate: 'required',
            StartTime: 'required|not_equal',
            EndTime: 'required|not_equal'
        });

        errors = validateTable(errors, this);
        $.each(form.find('table[name="locationTable"] td:nth-child(4)'), function (index, value) {
            if ($(value).text().trim() == '')
                errors.locationTable = "Semua lokasi harus memiliki pengawas";
        });

        setErrorMsg(this, errors);

        if (Object.keys(errors).length > 0) {
            swal('Gagal', errors[Object.keys(errors)[0]], 'error');
            return;
        }

        var formData = new FormData(this);
        var i = 0;

        addFormData(this, "[name='location']", function (index, data) {
            var id = $(data[1]).find('input').val().trim();
            var is_exists = false;

            for (var j = i - 1; j >= 0; j--) {
                if (formData.get('ExamScheduleLocations[' + j + '].LocationId') == id) {
                    is_exists = true;
                    break;
                }
            }

            if (!is_exists) {
                formData.set('ExamScheduleLocations[' + i + '].LocationId', id);
				//console.log(form.find('div[name="location"] table input[type="checkbox"][data-id="'+id+'"]').parent().attr('class'));
                var ipCheckbox = form.find('div[name="location"] table input[type="checkbox"][data-id="' + id + '"]');
                // DataTables may leave a row outside the current DOM page, and
                // the checkbox may not have an iCheck wrapper. Read the native
                // checkbox state instead of relying on the wrapper class.
                formData.set('ExamScheduleLocations[' + i + '].IsIpAddressActive', ipCheckbox.length && ipCheckbox.prop('checked') ? 1 : 0);

                var rows = form.find('div[name="location"] table input[type="hidden"][name="id"][value="' + id + '"]');
                $.each(rows, function (idx, val) {
                    formData.set('ExamScheduleLocations[' + i + '].ExamScheduleLocationInvigilators[' + idx + '].UserId', $($(val).parents('tr').children()[3]).find('input').val().trim());
                });

                i++;
            }
        });

        addFormData(this, "[name='corrector']", function (index, data) {
            formData.set('Users[' + index + '].Id', $(data[0]).find('input').val().trim());
        });

        formData.delete("id");
        formData.set("Id", $(this).find("input[type='hidden'][name='ExamScheduleId']").val().trim());
        formData.set('EndTime', $(this).find('input[name="EndTime"]').val().trim());

        console.log(formData);

        submit(errors, {
            url: '/ExamSchedule/' + type,
            data: formData,
            type: 'post',
            confirm: true,
            beforeSubmit: function () {
                form.find('button[type="submit"]').attr('disabled', 'disabled');
            },
            afterSubmit: function () {
                form.find('button[type="submit"]').removeAttr('disabled');
            }
        });
    });
}
