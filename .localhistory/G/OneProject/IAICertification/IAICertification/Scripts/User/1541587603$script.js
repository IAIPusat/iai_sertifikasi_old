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

        $(this).find('.role table').DataTable().rows().every(function (index) {
            var item = $(this.node()).children();
            var id = $(item[0]).find('input').val();

            for (var i = 0; i < 4; i++) {
                formData.set('UserMenuAccesses[' + i + '].MenuId', );
                formData.set('UserMenuAccesses[' + i + '].AccessId', );
            }

            formData.set('MembershipType1[' + index + '].Id', id == 0 ? index * -1 : id);
            formData.set('MembershipType1[' + index + '].Name', $(item[0]).find('span').html());
            formData.set('MembershipType1[' + index + '].Description', $(item[1]).html());
        });

        submit(errors, {
            url: '/MembershipType/' + type,
            data: formData,
            type: 'post',
            confirm: true
        });
    });
}