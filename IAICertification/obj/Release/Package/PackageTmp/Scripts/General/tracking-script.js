$(document).ready(function () {
    $('.date input').datepicker({
        format: 'dd MM yyyy'
    });

    function download(filename, hideCols) {
        var table = $('table').parent().clone();
        for (var i = 0; i < hideCols.length; i++) {
            $.each(table.find('table tr'), function (index, value) {
                $($(value).find('td')[hideCols[i]]).remove();
                $($(value).find('th')[hideCols[i]]).remove();
            });
        }
        table.find('table').attr('border', '1');


        var tr = table.find('table');
        var all = [];

        var text = "";
        $.each(table.find('table th'), function (i, v) {
            text += '" ' + v.innerHTML.trim().split('<div>').join('').split('</div>').join('\n').split('<span>').join('')
                                                                    .split('</span>').join('\n').split('<br>').join('').split('  ').join('')
                                                                    .split('\n\n').join('\n') + ' "';
            if (table.find('table th').last()[0] != v) text += ',';
        });
        all.push(text);

        tr.DataTable().rows().every(function (index) {
            var item = $(this.node());

            text = "";
            $.each(item.children(), function (i, v) {
                text += '" ' + v.innerHTML.trim().split('<div>').join('').split('</div>').join('\n').split('<span>').join('')
                                                                        .split('</span>').join('\n').split('<br>').join('').split('  ').join('')
                                                                        .split('\n\n').join('\n') + ' "';

                if (item.children().last()[0] != v) text += ',';
            });

            all.push(text);
        });

        all = all.join('\n');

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

        //saveAs(blobData, filename);
    }

    $('#btn-download').on('click', function () {
        var hideCols = $(this).attr('hideCols').split(",");
        var filename = 'Laporan ' + $(this).parents('.content').find('h3.panel-title').text();

        download(filename, hideCols);
    });
});