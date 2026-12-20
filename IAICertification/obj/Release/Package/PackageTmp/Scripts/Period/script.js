function formSubmit(type) {
    $('form').on('submit', function (e) {
        e.preventDefault();

        var form = $(this);

        var errors = validate(this, {
            Name: 'required',
            StartDate: 'required|max_equal_input',
            EndDate: 'required|min_equal_input',
            CertificationId: 'selected'
        });

        setErrorMsg(this, errors);
        
        submit(errors, {
            url: '/Period/' + type,
            type: 'post',
            data: new FormData(this),
            confirm: true,
            beforeSubmit: function () {
                form.find('button[type="submit"]').attr('disabled', 'disabled');
            },
            afterSubmit: function () {
                form.find('button[type="submit"]').removeAttr('disabled');
            }
        });
    });
}