function formSubmit(type) {
    var tempStorage = {};

    $('.time').datetimepicker({
        format: 'HH:mm'
    });

    function checkbox() {
        $('table').each(function (index, value) {
            $(value).DataTable().rows().every(function () {
                var node = $(this.node());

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
                order: order,
                drawCallback: function (settings) {
                    drawCallback(settings, this, columns);
                }
            });
        }
        else {
            table.DataTable({
                stateSave: false,
                autoWidth: false,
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
        var tab = form.find('table').find('input[type="hidden"][name="id"]');
        var modal = $('#' + name + 'Modal table');

        modal.DataTable().destroy();
        modal.find('tbody').html(tempStorage[modal.attr('saveAs')]);
        dataTable(modal);
        checkbox();

        $.each(tab, function (index, input) {
            var tr = modal.find('input[type="hidden"][value="' + input.value + '"]').parents('tr');
            modal.DataTable().row(tr).remove().draw();
        });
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
        var modal = $(this).parents('.modal').find('table tbody');
        var name = modal.parents('table').attr('saveAs');

        $.each(modal.find('input[type="checkbox"]:checked'), function (index, value) {
            var tr = $(value).parents('tr');
            var td = tr.children();

            if (name.toLowerCase() == "location") {
                var td1 = td;
                while (td1[2] == undefined) {
                    td1 = $(td1[1]).parents('tr').first().prev().children();
                }

                tab.DataTable().row.add([
                    $(td1[2]).html().trim(),
                    '<div class="row" >' +
                        '<div class="col-lg-7">' +
                            '<input type="hidden" name="id" value="' + $(td[0]).find('input[type="hidden"]').val().trim() + '" /><span>' + $(td[1]).html().trim() + '</span>' +
                        '</div>' +
                        '<div class="col-lg-4">' +
                            '<button type="button" class="btn btn-primary" name="btn-invigilator">Tambah Pengawas</button>'+
                        '</div>' +
                        '<div class="col-lg-1"><i class="fa fa-trash"></i></div>' +
                    '</div >',
                    '',
                    ''
                ]);
            }
            else if (name.toLowerCase() == "corrector") {
                tab.DataTable().row.add([
                    '<input type="hidden" name="id" value="' + $(td[0]).find('input[type="hidden"]').val().trim() + '" /><span>' + $(td[2]).html().trim() + '</span>',
                    '<i class="fa fa-trash"></i>'
                ]);
            }
            else {
                var tr1 = tempStorage['invigilator-row'];
                var td1 = tr1.children();

                if ($(td1[2]).html().trim() == '') {
                    $(td1[2]).html('<input type="hidden" name="UserId" value="' + $(td[0]).find('input[type="hidden"]').val().trim() + '" /><span>' + $(td[2]).html().trim() + '</span>');
                    $(td1[3]).html('<i class="fa fa-trash partial"></i>');
                }
                else {
                    tab.DataTable().row.add([
                        $(td1[0]).html().trim(),
                        $(td1[1]).html().trim(),
                        '<input type="hidden" name="UserId" value="' + $(td[0]).find('input[type="hidden"]').val().trim() + '" /><span>' + $(td[2]).html().trim() + '</span>',
                        '<i class="fa fa-trash partial"></i>'
                    ]);
                }
            }
        });

        tab.DataTable().destroy();
        dataTable(tab);
        checkbox();
        $(this).parents('.modal').modal('hide');
    });

    $('div[name="location"]').on('click', 'button[name="btn-invigilator"]', function () {
        $('#invigilatorModal').modal('show');
        
        var form = $(this).parents('.u-panel');
        var tab = form.find('table').find('input[type="hidden"][name="UserId"]');
        var modal = $('#invigilatorModal table');

        modal.DataTable().destroy();
        modal.find('tbody').html(tempStorage[modal.attr('saveAs')]);
        dataTable(modal);
        checkbox();

        $.each(tab, function (index, input) {
            var tr = modal.find('input[type="hidden"][value="' + input.value + '"]').parents('tr');
            modal.DataTable().row(tr).remove();
        });

        modal.DataTable().draw();

        tempStorage['form'] = form;
        tempStorage['invigilator-row'] = $(this).parents('tr');
    });

    $('select[name="CertificationId"]').on('change', function () {
        var formData = new FormData();
        formData.set('id', $(this).val().trim());

        refreshDropDown({
            url: '/Certification/GetCourses',
            data: formData
        }, $(this).parents('form').find('select[name="CourseId"]')[0], "Pilih Subjek Ujian");

        refreshDropDown({
            url: '/Period/GetByCertification',
            data: formData
        }, $(this).parents('form').find('select[name="PeriodId"]')[0], "Pilih Periode");
    });

    $('select[name="CourseId"]').on('change', function (e) {
        var form = $(this).parents('form');

        var formData = new FormData();
        formData.set('id', $(this).val().trim());

        submit({}, {
            url: '/Cost/GetByCourse',
            data: formData,
            type: 'post',
            success: function (response) {
                var data = JSON.parse(response);
                var table = form.find('div[name="fee"] table');

                table.DataTable().clear();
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
        var td = tr.children(); 

        if ($(this).hasClass('partial')) {
            var rowspan = $(td[1]).attr('rowspan');

            if (rowspan == undefined || rowspan > 1)
                table.DataTable().row(tr).remove().draw();
            else {
                $(td[2]).html('');
                $(td[3]).html('');
            }
            return;
        }

        for (var i = 0; i < rowspan; i++) {
            var temp = tr.next();

            table.DataTable().row(tr).remove().draw();
            tr = temp;
        }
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
        $.each(form.find('table[name="locationTable"] td:nth-child(3)'), function (index, value) {
            if ($(value).html().trim() == '')
                errors.locationTable = "Semua lokasi harus memiliki pengawas";
        });

        setErrorMsg(this, errors);

        if (Object.keys(errors).length > 0) return;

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

                var rows = form.find('div[name="location"] table input[type="hidden"][name="id"][value="' + id + '"]');
                $.each(rows, function (idx, val) {
                    formData.set('ExamScheduleLocations[' + i + '].ExamScheduleLocationInvigilators[' + idx + '].UserId', $($(val).parents('tr').children()[2]).find('input').val().trim());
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

        submit(errors, {
            url: '/ExamSchedule/' + type,
            data: formData,
            type: 'post',
            confirm: true
        });
    });
}