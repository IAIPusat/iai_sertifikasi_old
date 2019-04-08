$(document).ready(function () {
    var form = $('#form');

    $('#btnEdit').on('click', function () {
        //form.attr('action', '/UserRole/Index');
        //form.submit();

        var formData = new FormData();
        $.each($('table').find('td:nth-child(1)'), function (index, value) {
            value = $(value);

            formData.append("Ids[" + index + "].Key", value.find('input[type="hidden"]').val());
            formData.append("Ids[" + index + "].Value", value.find('input[type="checkbox"]').is(':checked'));
        });

        var request = new XMLHttpRequest();
        request.open("POST", "/Management/UserRole/Index");
        request.send(formData);

        window.location.href = '/Management/UserRole/Edit';
    });

    $('#btnDelete').on('click', function () {
        //form.attr('action', '/UserRole/Delete');

        var formData = new FormData();
        $.each($('table').find('td:nth-child(1)'), function (index, value) {
            value = $(value);

            formData.append("Ids[" + index + "].Key", value.find('input[type="hidden"]').val());
            formData.append("Ids[" + index + "].Value", value.find('input[type="checkbox"]').is(':checked'));
        });

        showAlert('confirmation', '', form, formData, '/UserRole');
    });
});