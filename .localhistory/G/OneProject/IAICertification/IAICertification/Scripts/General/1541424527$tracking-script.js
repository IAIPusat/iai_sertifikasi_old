$(document).ready(function () {
    $('.date').datepicker({
        format: 'mm/dd/yyyy'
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
        //console.log(tr.DataTable().columns().header());
        //tr.DataTable().columns().header().children().every(function (index) {
        //    console.log($(this.node()));
        //});
        var text = "";
        $.each(table.find('table th'), function (i, v) {
            text += '"' + v.innerHTML.trim() + '"';
            if (table.find('table th').last() != v) text += ',';
        });
        all.push(text);

        tr.DataTable().rows().every(function (index) {
            var item = $(this.node());

            text = "";
            $.each(item.children(), function (i, v) {
                text += '"' + v.innerHTML.trim() + '"';

                if (item.children().last() != v) text += ',';
            });

            all.push(text);
        });

        all = all.join('\n');

        //var fileType = "application/vnd.ms-excel";
        var fileType = "text/csv";

        var blobData = new Blob([all], {
            type: fileType
        });

        saveAs(blobData, filename);
    }

    $('#btn-download').on('click', function () {
        var hideCols = $(this).attr('hideCols').split(",");
        var filename = 'Laporan ' + $(this).parents('.content').find('h3.panel-title').text();

        download(filename, hideCols);
    });
});