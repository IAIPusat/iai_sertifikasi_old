$(document).ready(function () {
    $('select[name="CertificationId"]').on('change', function () {
        var formData = new FormData();
        formData.set("id", $(this).val());

        refreshDropDown({
            url: '/Certification/GetCoursesMember',
            data: formData
        }, $(this).parents('form').find('select[name="CourseId"]')[0], "Pilih Subjek Ujian");
    });

    $('form').on('submit', function (e) {
        e.preventDefault();

        var errors = validate(this, {
            CertificationId: 'selected',
            CaseTypeId: 'selected',
            CourseId: 'selected'
        });

        setErrorMsg(this, errors);

        submit(errors, {
            url: '/Exercise/Index',
            type: 'post',
            data: new FormData(this)
        });
    });
});