(function () {
    $('form').on('submit', function (e) {
        e.preventDefault();

        var errors = validate(this, {
            Email: 'required|email',
            Password: 'required'
        });

        $('#msg-Error').html('');
        $('#msg-Error').html(errors[Object.keys(errors)[0]]);

        submit(errors, {
            url: '/Auth/Admin',
            type: 'post',
            data: new FormData(this),
            error: function (response) {
                $('#msg-Error').html(response);
            }
        });
    });
})();