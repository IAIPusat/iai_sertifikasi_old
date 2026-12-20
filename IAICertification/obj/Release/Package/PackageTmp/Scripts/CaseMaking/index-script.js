$(document).ready(function () {
    var selectedCaseMakings = {};
    var table = $('#case-making-table').DataTable({
        processing: true,
        serverSide: true,
        stateSave: false,
        autoWidth: false,
        order: [[1, 'asc']],
        ajax: {
            url: '/CaseMaking/Data',
            type: 'POST',
            data: function (data) {
                data.__RequestVerificationToken = $('input[name="__RequestVerificationToken"]').first().val();
            }
        },
        language: {
            processing: 'Memuat data...',
            search: 'Cari:',
            lengthMenu: 'Tampilkan _MENU_ data',
            info: 'Menampilkan _START_-_END_ dari _TOTAL_ data',
            infoEmpty: 'Tidak ada data',
            zeroRecords: 'Data tidak ditemukan',
            paginate: { previous: 'Sebelumnya', next: 'Berikutnya' }
        },
        columns: [
            { data: 'id', orderable: false, searchable: false, render: function (id) {
                return '<input type="checkbox" class="case-making-select" value="' + id + '" ' + (selectedCaseMakings[id] ? 'checked' : '') + ' />';
            } },
            { data: 'certification', render: escapeTableText },
            { data: 'course', render: escapeTableText },
            { data: 'caseRole', render: escapeTableText },
            { data: 'caseType', render: escapeTableText },
            { data: 'count' },
            { data: 'makers', orderable: false, render: escapeTableText },
            { data: 'reviewers', orderable: false, render: escapeTableText }
        ]
    });

    function escapeTableText(value) {
        return $('<div/>').text(value == null ? '' : value).html();
    }

    window.getCaseMakingSelectedIds = function () { return selectedCaseMakings; };

    $('#case-making-table').on('change', '.case-making-select', function () {
        var id = String(this.value);
        if (this.checked) selectedCaseMakings[id] = true;
        else delete selectedCaseMakings[id];
        updateSelectAll();
    });

    $('input[type="checkbox"][name="select-all"]').on('change', function () {
        var checked = this.checked;
        table.rows({ page: 'current' }).nodes().to$().find('.case-making-select').each(function () {
            this.checked = checked;
            var id = String(this.value);
            if (checked) selectedCaseMakings[id] = true;
            else delete selectedCaseMakings[id];
        });
    });

    function updateSelectAll() {
        var currentRows = table.rows({ page: 'current' }).nodes().to$().find('.case-making-select');
        $('input[type="checkbox"][name="select-all"]').prop('checked', currentRows.length > 0 && currentRows.filter(':checked').length === currentRows.length);
    }

    table.on('draw.dt', updateSelectAll);

    function getSelectedFormData() {
        var formData = new FormData();
        var index = 0;
        Object.keys(selectedCaseMakings).forEach(function (id) {
            formData.append('Ids[' + index + '].Key', id);
            formData.append('Ids[' + index + '].Value', true);
            index++;
        });
        return formData;
    }

    function validateSelection() {
        if (Object.keys(selectedCaseMakings).length > 0) return true;
        swal('Error', 'Pengaturan pembuat soal dan reviewer harus dipilih', 'error');
        return false;
    }

    $('#btnEdit').on('click', function () {
        if (!validateSelection()) return;
        submit({}, { url: '/CaseMaking/Index', type: 'post', data: getSelectedFormData() });
    });

    $('#btnDelete').on('click', function () {
        if (!validateSelection()) return;
        showAlert('', getSelectedFormData(), '/CaseMaking');
    });
});
