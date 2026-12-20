function formSubmit(type) {
    $('[btn-type="add"]').on('click', function () {
        var container = $(this).parents('form').find('[name="' + $(this).attr('to') + '"]');
        var row = container.find('.row').first().clone();

        row.find('input[type="text"]').val('');
        row.find('input[type="hidden"]').val(0);
        row.find('span[type="error-msg"]').html('');

        container.append(row);
    });

    $('div[name="subMaterial"]').on('click', '[btn-type="remove"]', function () {
        var rows = $(this).parents('div[name="subMaterial"]').children();

        if (rows.length > 1)
            $(this).parents('.row').first().remove();
    });

    $('select[name="CertificationId"]').on('change', function () {
        var formData = new FormData();
        formData.set('id', $(this).val());

        refreshDropDown({
            url: '/Certification/GetCourses',
            data: formData
        }, $(this).parents('form').find('select[name="Syllabus.CourseId"]')[0], 'Pilih Subjek Ujian');
    });

    function setSubMaterialError(item, error) {
        $(item).parents('.form-group').first()
            .find('span[type="error-msg"]').html(error);
    }

    function validateSubMaterial(form, errors) {
        $.each($(form).find('input[name="SubMaterial"]'), function (index, item) {
            if (getVal(item) == '') {
                errors.SubMaterial = getName(item) + ' tidak boleh kosong';
                setSubMaterialError(item, errors.SubMaterial);
            }
            else {
                var count = 0;
                $.each($(this).parents('form').find('input[name="SubMaterial"]'), function (idx, val) {
                    if (getVal(val) != '' && getVal(val) == getVal(item)) count++;
                });

                if (count > 1) {
                    errors.SubMaterial = getName(item) + ' tidak boleh sama';
                    setSubMaterialError(item, errors.SubMaterial);
                }
            }
        });
    }

    $('form').on('submit', function (e) {
        e.preventDefault();

        var errors = validate(this, {
            'Syllabus.Name': 'required',
            'CertificationId': 'selected',
            'Syllabus.CourseId': 'selected',
            'Syllabus.UnderstandingLevelId': 'selected',
            'Syllabus.ValidFrom': 'required|max_equal_input',
            'Syllabus.ValidTo': 'min_equal_input',
            'Syllabus.Material': 'required'
        });

        setErrorMsg(this, errors);

        validateSubMaterial(this, errors);

        if (Object.keys(errors).length > 0) return;

        var formData = new FormData(this);

        $.each($(this).find('div[name="subMaterial"] input[type="text"]'), function (index, value) {
            var text = $(value).val();
            var id = $(value).prev().val();

            formData.set("SubMaterials[" + index + "].Key", id == 0 ? (index * -1) : id);
            formData.set("SubMaterials[" + index + "].Value", text);
        });

        for (var pair of formData.entries()) {
            console.log(pair[0] + ', ' + pair[1]);
        }

        submit({}, {
            url: '/Syllabus/' + type,
            type: 'post',
            data: formData,
            confirm: true
        });
    });
}