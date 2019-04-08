function formSubmit(type) {
    $('form').on('submit', function (e) {
        e.preventDefault();

        var errors = validate(this, {
            'UserName': 'required',
            'Email': 'required',
            'Password': 'required'
        });

        setErrorMsg(this, errors);

        var formData = new FormData(this);

        var count = 0;
        $(this).find('.role table').DataTable().rows().every(function (index) {
            var item = $(this.node()).children();
            var id = $(item[0]).find('input').val();

            for (var i = 0; i < 4; i++) {
                if ($(item[i + 1]).find('input').is(':checked')) {
                    formData.set('UserMenuAccesses[' + index * 4 + i + '].MenuId', );
                    formData.set('UserMenuAccesses[' + index * 4 + i + '].AccessId', );
                    count++;
                }
            }
        });

        submit(errors, {
            url: '/User/' + type,
            data: formData,
            type: 'post',
            confirm: true
        });
    });
}