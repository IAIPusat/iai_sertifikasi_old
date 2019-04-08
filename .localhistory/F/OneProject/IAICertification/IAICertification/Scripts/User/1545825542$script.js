function formSubmit(type) {
    $('form').on('submit', function (e) {
        e.preventDefault();

        $(this).find('table .fa-save').click();
        if ($(this).find('table input').not('[type="checkbox"]').not('[type="hidden"]').length > 1) return;

        var errors;

        if (type == "Add") {
            errors = validate(this, {
                'Username': 'required',
                'Email': 'required',
                'Password': 'required'
            });
        }
        else {
            errors = validate(this, {
                'Username': 'required',
                'Email': 'required'
            });
        }

        setErrorMsg(this, errors);

        var formData = new FormData(this);

        var count = 0;
        console.log($(this).find('.role table'));
        $(this).find('.role table').DataTable().rows().every(function (index) {
            var item = $(this.node()).children();
            var id = $(item[0]).attr('data-id').trim();

            for (var i = 0; i < 4; i++) {
                console.log($(item[i + 1]).find('input').is(':checked'));
                if ($(item[i + 1]).find('input').is(':checked')) {
                    formData.set('UserMenuAccesses[' + count + '].MenuId', id);
                    formData.set('UserMenuAccesses[' + count + '].AccessId', $(item[i + 1]).find('input').val());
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