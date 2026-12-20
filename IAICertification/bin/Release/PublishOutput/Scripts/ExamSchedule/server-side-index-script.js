$(document).ready(function () {
    if (window.examScheduleServerTableInitialized) return;
    window.examScheduleServerTableInitialized = true;

    var selected = {};
    if ($.fn.DataTable.isDataTable('#exam-schedule-table')) {
        $('#exam-schedule-table').DataTable().destroy();
    }
    var table = $('#exam-schedule-table').DataTable({
        processing: true,
        serverSide: true,
        searching: true,
        autoWidth: false,
        order: [[4, 'asc']],
        ajax: {
            url: '/ExamSchedule/Data',
            type: 'POST',
            data: function (data) {
                data.certificationId = $('#filter-certification').val();
                data.examDate = $('#filter-exam-date').val();
                data.__RequestVerificationToken = $('input[name="__RequestVerificationToken"]').val();
            }
        },
        columns: [
            {
                data: 'id', orderable: false, searchable: false,
                render: function (id) {
                    return '<input type="checkbox" class="schedule-select" data-id="' + id + '" ' + (selected[id] ? 'checked' : '') + ' />';
                }
            },
            { data: 'certification' },
            { data: 'period' },
            { data: 'course' },
            { data: 'examDate' },
            { data: 'time', orderable: false, searchable: false },
            {
                data: null, orderable: false, searchable: false,
                render: function (data, type, row) {
                    var actions = row.canSynchronize
                        ? '<button type="button" name="btn-synchronize" data-id="' + row.id + '" class="btn btn-primary">Sinkronisasi</button> '
                        : '';
                    return actions + '<a href="' + row.detailUrl + '" class="btn btn-warning" style="color:white">Lihat Peserta</a>';
                }
            }
        ],
        drawCallback: function () {
            var checkboxes = $('#exam-schedule-table tbody input.schedule-select');
            checkboxes.iCheck({ checkboxClass: 'icheckbox_flat-red' });
            checkboxes.each(function () {
                if (selected[$(this).data('id')]) $(this).iCheck('check');
                else $(this).iCheck('uncheck');
            });
        }
    });

    function selectedFormData() {
        var formData = new FormData();
        var index = 0;
        Object.keys(selected).forEach(function (id) {
            if (!selected[id]) return;
            formData.append('Ids[' + index + '].Key', id);
            formData.append('Ids[' + index + '].Value', 'true');
            index++;
        });
        return formData;
    }

    function hasSelection() {
        return Object.keys(selected).some(function (id) { return selected[id]; });
    }

    $('#exam-schedule-table').on('ifChanged change', 'input.schedule-select', function () {
        selected[$(this).data('id')] = $(this).is(':checked');
    });

    $('#btnFilter').on('click', function () { table.ajax.reload(); });
    $('#btnResetFilter').on('click', function () {
        $('#filter-certification').val('');
        $('#filter-exam-date').val('');
        table.ajax.reload();
    });

    $('#btnEdit').on('click', function () {
        if (!hasSelection()) {
            swal('Error', 'Jadwal ujian harus dipilih', 'error');
            return;
        }
        submit({}, { url: '/ExamSchedule/Index', type: 'post', data: selectedFormData() });
    });

    $('#btnDelete').on('click', function () {
        if (!hasSelection()) {
            swal('Error', 'Jadwal ujian harus dipilih', 'error');
            return;
        }
        submit({}, { url: '/ExamSchedule/Delete', type: 'post', data: selectedFormData(), confirm: true });
    });

    $('body').on('click', 'button[name="btn-synchronize"]', function () {
        var formData = new FormData();
        formData.set('id', $(this).attr('data-id'));
        submit({}, {
            url: '/ExamSchedule/Synchronize',
            data: formData,
            type: 'post',
            loading: true,
            success: function (response) {
                swal('Berhasil', response, 'success').then(function () { table.ajax.reload(null, false); });
            }
        });
    });
});
