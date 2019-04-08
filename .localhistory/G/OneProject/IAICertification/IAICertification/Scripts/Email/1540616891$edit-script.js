$(document).ready(function () {
    $('form').on('submit', function (e) {
        e.preventDefault();

        var errors = validate(this, {
            'Name': 'required'
        });

        var errors = validateCKEditor({}, this);

        setErrorMsg(this, errors);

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