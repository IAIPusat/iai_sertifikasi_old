$(document).ready(function () {
    $('.ck-editor').each((idx, elm) => {
        CKEDITOR.replace(elm.id);
    });
    $('#btn-submit').on('click', function () {
        var form = $('#form-review')[0];
        var formData = new FormData(form);

        var errors = validateCKEditor({}, form);

        setErrorMsg(form, errors);

        submit(errors, {
            url: '/Case/Review',
            type: 'post',
            data: formData,
            confirm: true
        });
        //var request = new XMLHttpRequest();
        //request.open("POST", "/Case/Review");
        //request.send(formData);
        //request.onload = function () {
        //    if (this.response == "success") {
        //        window.location.href = "/CaseReview"
        //    }
        //    else
        //        return false;
        //}
    });
    $('#view-history').on('click', function () {
        $('#historyModal').modal();
    });
});