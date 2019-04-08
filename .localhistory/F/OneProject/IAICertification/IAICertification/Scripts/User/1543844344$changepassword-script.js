$(document).ready(function () {
    $('form').on('submit', function (e) {
        e.preventDefault();

        var errors = validate(this, {
                'OldPassword': 'required',
                'NewPassword': 'required',
                'ConfirmNewPassword': 'required'
            });
        
        setErrorMsg(this, errors);

        

        var formData = new FormData(this);

        submit(errors, {
            url: '/User/ChangePassword',
            data: formData,
            type: 'post',
            confirm: true
        });
    });
});