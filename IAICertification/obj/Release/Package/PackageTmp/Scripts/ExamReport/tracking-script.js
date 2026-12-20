$(document).ready(function () {
    var tables = $('.table');
    tables.parent().css('overflow-x', 'scroll');
    tables.parent().css('padding', '0');

    tables.parent().parent().css('margin', '0');
    
    $('#CertificationId').on('change', function () {
        var formData = new FormData();
        formData.set('id', $(this).val());

        refreshDropDown({
            url: '/Certification/GetCoursesAdmin',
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

        submit({}, {
            url: '/ExamReport/Download',
            data: formData,
            type: 'post',
            success: function (response) {
                var data = JSON.parse(response);
                var all = [];

                console.log(data);

                all.push('"Sertifikasi","Subjek Ujian","Tanggal Ujian","Waktu Ujian","Wilayah","Lokasi","Email IAI","No Anggota","Nama","Status"');
                $.each(data, function (i, v) {
                    all.push('"' + v.Sertifikasi + '","' + v.Subjek_Ujian + '","' + v.Tanggal_Ujian + '","' + v.Waktu_Ujian + '","' + v.Wilayah + '","' + v.Lokasi_Ujian + '","' + v.EmailIAI + '","' + v.No_Anggota + '","' + v.Nama + '","' + v.Status +'"');
                });

                all = all.join('\n');

                var filename = "Daftar Peserta";

                var formData = new FormData();
                formData.set("data", all);
                formData.set("title", filename);

                submit({}, {
                    url: '/File/ExportToExcelAdmin',
                    data: formData,
                    type: 'post',
                    success: function (response) {
                        var a = '<a id="link-download" download="' + filename + '.xlsx" href="' + response + '"></a>'
                        $('body').append(a);

                        $('body').find('a#link-download')[0].click();
                        $('body').find('a#link-download').remove();
                    }
                });

                //var fileType = "text/csv";

                //var blobData = new Blob([all], {
                //    type: fileType
                //});

                //saveAs(blobData, "Daftar Peserta.csv");
            }
        });
    });
});