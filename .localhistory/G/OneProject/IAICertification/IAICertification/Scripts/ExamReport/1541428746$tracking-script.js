$(document).ready(function () {
    var tables = $('.table');
    tables.parent().css('overflow-x', 'scroll');
    tables.parent().css('padding', '0');

    tables.parent().parent().css('margin', '0');
    
    $('#CertificationId').on('change', function () {
        var formData = new FormData();
        formData.set('id', $(this).val());

        refreshDropDown({
            url: '/Certification/GetCourses',
            data: formData,
            type: 'post'
        }, $('#CourseId')[0], 'Semua');

        refreshDropDown({
            url: '/Period/GetByCertification',
            data: formData,
            type: 'post'
        }, $('#PeriodId')[0], 'Semua');
    });
    $('#CertificationId').change();

    $('.btn-unduh').on('click', function () {
        var formData = new FormData();
        formData.set('id', $(this).attr('data').trim())

        console.log($(this).attr('data').trim());

        submit({}, {
            url: '/ExamReport/Download',
            data: formData,
            type: 'post',
            success: function (response) {
                var data = JSON.parse(response);
                var all = [];

                all.push('"Sertifikasi", "Subjek Ujian", "Tanggal Ujian", "Waktu Ujian", "Wilayah", "Lokasi", "Email IAI", "No Anggota", "Nama", "Status"');
                $.each(data, function (i, v) {
                    all.push('"' + v.Sertifikasi + '", "' + v.Subjek_Ujian + '", "' + v.Tanggal_Ujian + '", "' + v.Waktu_Ujian + '", "' + v.Wilayah + '", "' + v.Lokasi_Ujian + '", "' + v.EmailIAI + '", "' + v.No_Anggota + '", "' + v.Nama + '", "' + v.Status+'"');
                });

                all = all.join('\n');

                var fileType = "text/csv";

                var blobData = new Blob([all], {
                    type: fileType
                });

                saveAs(blobData, filename);
            }
        });
    });
});