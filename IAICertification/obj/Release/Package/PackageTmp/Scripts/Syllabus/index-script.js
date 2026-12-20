$(document).ready(function () {
    index('/Syllabus', 'Silabus harus dipilih');

    $('select[name="CertificationId"]').on('change', function () {
        var formData = new FormData();
        formData.set('id', $(this).val());

        refreshDropDown({
            url: '/Certification/GetCoursesAdmin',
            data: formData
        }, $(this).parents('form').find('select[name="CourseId"]')[0], 'Semua');
    });
});