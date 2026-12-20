﻿$(document).ready(function () {
    var tables = $('.table');
    tables.parent().css('overflow-x', 'scroll');
    tables.parent().css('padding', '0');

    tables.parent().parent().css('margin', '0');

    var tabels = $('.table').DataTable({
        stateSave: true,
        autoWidth: false,
        ordering: false,
        destroy: true
    });

    $('.btn-download-case').on('click', function (e) {
        e.preventDefault();

        const id = $(this).attr("data-id");

        submit({}, {
            url: '/Case/GetTutorCases?id=' + id,
            type: 'get',
            success: function (response) {
                response = JSON.parse(response);

                const all = processResponse(response);
                const filename = "Kumpulan-Soal-" + id;

                const formData = new FormData();
                formData.set("data", all);
                formData.set("title", filename);

                submit({}, {
                    url: '/File/ExportToExcelTutor',
                    data: formData,
                    type: 'post',
                    success: function (response) {
                        var a = '<a id="link-download" download="' + filename + '.xlsx" href="' + response + '"></a>'
                        $('body').append(a);

                        $('body').find('a#link-download')[0].click();
                        $('body').find('a#link-download').remove();
                    }
                });
            }
        });

    });

    function processResponse(response) {
        let texts = [];

        texts.push('"ID Soal","Sertifikasi","Subjek Ujian","Tipe Soal","Jenis Soal","Kesulitan Soal","Grup Soal","Pertanyaan","Jawaban"');
        $.each(response, function (idx, val) {
            const text = '"' + val.Id + '","' + val.Certification + '","' + val.Course
                + '","' + val.CaseRole + '","' + val.CaseType + '","' + val.CaseDifficulty
                + '","' + (val.GroupId || "") + '","'
                + convertText(val.Question) + '","'+ convertText(val.Answer) + '"';
            texts.push(text);
        });

        return texts.join('\n');
    }

    function convertText(text) {
        var e = document.createElement('div');
        e.innerHTML = text;

        var a = document.createElement('div');
        a.innerHTML = e.childNodes.length === 0 ? "" : e.childNodes[0].nodeValue

        return a.innerText;
    }
});