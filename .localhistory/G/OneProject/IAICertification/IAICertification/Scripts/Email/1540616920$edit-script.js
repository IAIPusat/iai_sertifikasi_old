$(document).ready(function () {
    $('form').on('submit', function (e) {
        e.preventDefault();

        var errors = validate(this, {
            'Name': 'required'
        });

        errors = validateCKEditor(errors, this);

        setErrorMsg(this, errors);

        if ()

        var formData = new FormData(this);
        formData.set("Name", $('input[name="Name"]').val().trim());
        formData.set("Content", $('<div />').text(CKEDITOR.instances['Content'].getData()).html().trim());

        submit(errors, {
            url: '/Email/Edit',
            type: 'post',
            data: formData,
            confirm: true
        });
    });
});