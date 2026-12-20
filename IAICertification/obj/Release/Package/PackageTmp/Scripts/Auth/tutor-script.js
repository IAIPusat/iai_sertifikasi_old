$(document).ready(function () {
    $('form').on('submit', function (e) {
        e.preventDefault();

        var form = $(this);
        var error = form.find('.loginError');

        error.addClass('hidden');

        if (form.find('input[name="Email"]').val() == '') {
            error.find('span').html('Email tidak boleh kosong');
            error.removeClass('hidden');
        }
        else if (form.find('input[name="Password"]').val() == '') {
            error.find('span').html('Password tidak boleh kosong');
            error.removeClass('hidden');
        }
        else 
        {
            var req = new XMLHttpRequest();
            req.open('post', '/Auth/Tutor');
            req.send(new FormData(form[0]));

            req.onload = function () {
                var resp = JSON.parse(this.response);

                if (resp.status == 'success')
                    window.location.href = resp.message;
                else {
                    error.find('span').html(resp.message);
                    error.removeClass('hidden');
                }
            }
        }
    });
});