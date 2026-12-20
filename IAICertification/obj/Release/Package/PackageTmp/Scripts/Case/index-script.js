$(document).ready(function () {
    function getFormData() {
        var formData = new FormData();

        var i = 0;
        $('table').DataTable().rows().every(function (index) {
            var td = $($(this.node()).children()[0]);

            if (td.find('input[type="checkbox"]').is(':checked')) {
                formData.append("Ids[" + i + "].Key", td.find('input[type="hidden"]').val());
                formData.append("Ids[" + i + "].Value", td.find('input[type="checkbox"]').is(':checked'));

                i++;
            }
        });

        return formData;
    }

    function validate() {
        var isValid = false;

        $('table').DataTable().rows().every(function () {
            if (!isValid)
                isValid = $($(this.node()).children()[0]).find('input[type="checkbox"]:checked').length > 0;
        });

        if (!isValid)
            swal('Error', "Soal harus dipilih", 'error');
        
        return isValid;
    }

    $("#btnAturSoal").click(function () {
        if (!validate()) return;

        submit({}, {
            url: '/Case/Index',
            type: 'post',
            data: getFormData(),
        });
    });

    $('#btnShowHistory').click(function () {
        var isDisplay = $('#displayHistory').val();
        if (isDisplay == 'display') {
            window.location.href = "/Case/Index?DisplayHistory=no"
        }
        else {
            window.location.href = "/Case/Index?DisplayHistory=display"
        }
    });

    $('#CertificationId').on('change', function () {
        var formData = new FormData();
        formData.set('id', $(this).val());

        refreshDropDown({
            url: '/Certification/GetCoursesAdmin',
            data: formData,
            type: 'post'
        }, $('#CourseId')[0], 'Semua');
    });
    $('#CertificationId').change();
});