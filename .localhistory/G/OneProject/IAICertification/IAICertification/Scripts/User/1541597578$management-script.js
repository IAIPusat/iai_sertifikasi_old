$(document).ready(function () {
    function showAlertv1(message, formData, url) {
        message = message || 'Data yang telah diubah, tidak dapat dikembalikan.';

        swal({
            title: 'Apakah anda yakin?',
            text: message,
            type: 'warning',
            allowOutsideClick: false,
            allowEscapeKey: false,
            showCancelButton: true,
            customClass: 'swalustom',
            confirmButtonColor: '#e54a4e',
            cancelButtonColor: '#cdcdcd',
            confirmButtonText: ' &nbsp; Ya &nbsp; ',
            cancelButtonText: 'Tidak'
        }).then(function (isConfirm) {
            if (isConfirm) {
                submit({}, {
                    url: url + '/Delete',
                    type: 'post',
                    data: formData
                });
            }
        });
    };

    function index(baseUrl, validationMessage) {
        function getFormData() {
            var formData = new FormData();

            var table = $('table');
            table.DataTable().rows().every(function (index) {
                var node = $(this.node());

                formData.append("Ids[" + index + "].Key", node.find('input[type="hidden"]').val());
                formData.append("Ids[" + index + "].Value", node.find('input[type="checkbox"]').is(':checked'));
            });

            return formData;
        }

        function validate() {
            var isValid = $('table')
                .find('td:first-child')
                .find('input[type="checkbox"]:checked').length > 0;

            if (!isValid)
                swal('Error', validationMessage, 'error');

            return isValid;
        }

        $('#btnEdit').on('click', function () {
            if (!validate()) return;

            submit({}, {
                url: baseUrl + '/Management',
                type: 'post',
                data: getFormData(),
            });
        });

        $('#btnDelete').on('click', function () {
            if (!validate()) return;

            showAlertv1('', getFormData(), baseUrl);
        });
    }

    index('/User', 'User harus dipilih');
});