$(document).ready(function () {
    $('form').on('submit', function (e) {
        e.preventDefault();

        var errors = validate(this, {
                'OldPassword': 'required',
                'NewPassword': 'required',
                'ConfirmNewPassword': 'required'
            });
        
        setErrorMsg(this, errors);

        if (Object.keys(errors).length > 0) return;

        if ($('input[name="NewPassword"]').val() != $('input[name="ConfirmNewPassword"]').val()) {
            var message = 'Password baru dan konfirmasi password baru harus sama';

            $('span[type="error-msg"][for="NewPassword"]').html(message);
            $('span[type="error-msg"][for="ConfirmNewPassword"]').html(message);

            return;
        }

        var formData = new FormData(this);

        submit(errors, {
            url: '/User/ChangePassword',
            data: formData,
            type: 'post',
            confirm: true
        });
    });
});