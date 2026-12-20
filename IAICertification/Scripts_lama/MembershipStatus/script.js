function formSubmit(action, type) {
    $('form').on('submit', function (e) {
        e.preventDefault();

        var errors = validate(this, {
            Name: 'required',
            Count: 'required'
        });

        setErrorMsg(this, errors);

        submit(errors, {
            url: '/' + action + '/' + type,
            type: 'post',
            data: new FormData(this),
            confirm: true
        });
    });
}