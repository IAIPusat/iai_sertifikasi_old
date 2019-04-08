$(document).ready(function () {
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

            showAlert('', getFormData(), baseUrl);
        });
    }

    index('/User', 'User harus dipilih');
});