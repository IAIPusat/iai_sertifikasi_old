$(document).ready(function () {
    $('.ck-editor').each((idx, elm) => {
        CKEDITOR.replace(elm.id);
    });
    $('#btn-submit').on('click', function () {
        var form = $('#form-review')[0];
        var formData = new FormData(form);

        var errors = validateCKEditor({}, form);

        console.log($('input[type="radio"][name="Status"]:checked').val());
        if ($('input[type="radio"][name="Status"]:checked').val() == undefined) {
            errors.Status = 'Status review harus dipilih';
        }
        
        setErrorMsg(form, errors);

        if (Object.keys(errors).length > 0) return;

        formData.set('caseReview.Status', $('#form-review').find('input[type="radio"][name="Status"]:checked').attr('value').trim());
        formData.set('caseReview.Review', $('<div />').text(CKEDITOR.instances['Review'].getData()).html());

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