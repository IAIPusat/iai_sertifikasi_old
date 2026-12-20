function getName(input) {
    return input.getAttribute('validationName') || input.getAttribute('name');
}

function getVal(input) {
    return input.value.trim();
}

function getCKEditorData(name) {
    return $('<div />').text(CKEDITOR.instances[name].getData()).html().trim()
}

function getError(form, input, rule) {
    function compare_input(input, comparator) {
        var v1 = input.value;
        var input2 = form.querySelector('[name="' + input.getAttribute('compare') + '"]');
        var v2 = input2.value;

        return {
            isValid: comparator(v1, v2),
            comparator: input2
        };
    }

    function compare(input, comparator) {
        var type = input.getAttribute("type");
        var v1 = input.value;
        var v2 = input.getAttribute('compare');
        var isValid = type.toLowerCase() == 'number' ? comparator(v1, v2) : comparator(v1.length, v2);

        return {
            isValid: isValid,
            comparator: v2,
            type: type
        }
    }

    var defined_rules = {
        required: function (input) {
            if (getVal(input) == "")
                return getName(input) + " tidak boleh kosong";
        },
        selected: function (input) {
            if (getVal(input) == "")
                return getName(input) + " harus dipilih";
        },
        checked: function (input) {
            if (!input.checked)
                return getName(input) + " harus disetujui";
        },
        email: function (input) {
            var val = getVal(input);
            var len = val.length - 1;
            var isValid =
                val.indexOf('@') > 0 && val.indexOf('.') > 0 &&
                val.indexOf('@') < len && val.indexOf('.') < len &&
                val.indexOf('@.') < 0 && val.indexOf('.@') < 0;

            if (!isValid)
                return "Format " + getName(input) + " tidak valid";
        },
        table_exists: function (input) {
            var value = getVal(input);
            var table = form.querySelector('[name="' + input.getAttribute('table') + '"]');
            var isExists = false;
            $(table).DataTable().rows().every(function () {
                var x = $(this.node()).children()[0];
                x = $(x).find('span')[0];

                isExists = (!isExists ? x.innerText == value : isExists)
            });

            if (isExists)
                return getName(input) + ' ' + value + ' sudah ada';
        },
        max_equal_input: function (input) {
            var result = compare_input(input, function (v1, v2) {
                return v2 == "" ? false : new Date(v1) > new Date(v2);
            });

            if (result.isValid)
                return getName(input) + ' harus lebih kecil atau sama dengan ' + getName(result.comparator);
        },
        min_equal_input: function (input) {
            var result = compare_input(input, function (v1, v2) {
                if (v1 != "" && v2 == "")
                    return true;
                else if (v1 != "" && v2 != "")
                    return new Date(v1) < new Date(v2);
                else
                    return false;
            });

            if (result.isValid)
                return getName(input) + ' harus lebih besar atau sama dengan ' + getName(result.comparator);
        },
        max_input: function (input) {
            var result = compare_input(input, function (v1, v2) {
                return v2 == "" ? false : new Date(v1) > new Date(v2);
            });

            if (result.isValid)
                return getName(input) + ' harus lebih kecil ' + getName(result.comparator);
        },
        min_input: function (input) {
            var result = compare_input(input, function (v1, v2) {
                if (v1 != "" && v2 == "")
                    return true;
                else if (v1 != "" && v2 != "")
                    return new Date(v1) < new Date(v2);
                else
                    return false;
            });

            if (result.isValid)
                return getName(input) + ' harus lebih besar ' + getName(result.comparator);
        },
        equal: function (input) {
            var result = compare(input, function (v1, v2) {
                return v1 != v2;
            });

            if (result.isValid)
                return getName(input) + ' harus sama dengan ' + result.comparator + (result.type == 'text' ? ' karakter' : '');
        },
        not_equal: function (input) {
            var result = compare_input(input, function (v1, v2) {
                console.log(v1, v2, v1 == v2);
                return v1 == v2;
            });

            if (result.isValid)
                return getName(input) + ' tidak boleh sama dengan ' + getName(result.comparator) + (result.type == 'text'? ' karakter' : '');
        },
        min: function () {
            var result = compare(input, function (v1, v2) {
                return v1 < v2;
            });

            if (result.isValid)
                return getName(input) + ' harus minimal ' + result.comparator + (result.type == 'number' ? '' : ' karakter');
        }
    }

    return defined_rules[rule](input);
}

function addFormData(form, container, callback) {
    var tr = $(form).find('div.u-panel' + container + ' table');

    tr.DataTable().rows().every(function (index) {
        callback(index, $(this.node()).children());
    });
}

function validateCKEditor(errors, form) {
    var textareas = form.querySelectorAll('textarea.ckeditor');
    textareas.forEach(x => {
        var name = x.getAttribute('name');

        if (getCKEditorData(name) == '')
            errors[name] = getName(x) + ' tidak boleh kosong';
    });

    return errors;
}

function validateTable(errors, form) {
    var tables = form.querySelectorAll('.must-exists');
    tables.forEach(x => {
        var name = x.getAttribute('name');

        if (x.querySelectorAll('tbody tr')[0].childNodes.length < 2)
            errors[name] = getName(x) + ' harus ada';
    });

    return errors;
}

function setErrorMsg(form, errors) {
    form.querySelectorAll('[type="error-msg"]').forEach(x => {
        x.innerHTML = errors[x.getAttribute('for')] || '';
    });
}

function refreshDropDown(request, select, msg) {
    if (request['data'].get('id') == '') {
        select.innerHTML = '<option value>' + msg + '</option>';
        return;
    }

    submit({}, {
        url: request['url'],
        type: 'post',
        data: request['data'],
        select: function (response) {
            var value = select.getAttribute("value") || select.value;

            select.innerHTML = '<option value>' + msg + '</option>';

            response = JSON.parse(response);
            response.forEach(x => {
                var option = document.createElement("option");
                option.setAttribute('value', x.Id);
                option.innerHTML = x.Name;

                select.appendChild(option);
            });

            var option = select.querySelector('option[value="' + value + '"]');
            if (option != null)
                option.setAttribute('selected', 'selected');
            else {
                value = select.value;
                option = select.querySelector('option[value="' + value + '"]');
                if (option != null)
                    option.setAttribute('selected', 'selected');
                else 
                    select.querySelector('option:first-child').setAttribute('selected', 'selected');
            }
        }
    });
}

function validate(form, definition) {
    var errors = {};

    for (var name in definition) {
        var element = form.querySelector('[name="' + name + '"]');
        var rules = definition[name].split("|");

        rules.some(function (rule) {
            var error = getError(form, element, rule);

            if (error != undefined) {
                errors[name] = error;
                return true;
            }
        });
    }
    return errors;
}

function completeRequest(request) {
    request.confirm = request.confirm || false;
    request.redirect = request.redirect || function (response) {
        window.location.href = response;
    };
    request.error = request.error || function (response) {
        swal('Gagal', response, 'error');
    };
    request.success = request.success || function (response) {
        swal('Berhasil', response, 'success');
    }
    request.successAndRedirect = request.successAndRedirect || function (response) {
        swal('Berhasil', response.message, 'success').then(function (value) {
            window.location.href = response.url;
        });
    }
    request.warningAndRedirect = request.warningAndRedirect || function (response) {
        swal('Berhasil', response.message, 'warning').then(function (value) {
            window.location.href = response.url;
        });
    }

    return request;
}

function submit(errors, request) {
    if (Object.keys(errors).length <= 0) {
        request = completeRequest(request);

        //request['beforeSubmit'] = request['beforeSubmit'] || function () {}
        //request['beforeSubmit']();

        if (request["confirm"]) {
            swal({
                title: 'Apakah anda yakin?',
                text: 'Pastikan data yang dimasukkan sudah benar',
                type: 'warning',
                allowOutsideClick: false,
                allowEscapeKey: false,
                showCancelButton: true,
                customClass: 'swalustom',
                confirmButtonColor: '#e54a4e',
                cancelButtonColor: '#cdcdcd',
                confirmButtonText: ' &nbsp; Ya &nbsp; ',
                cancelButtonText: 'Tidak'
            }).then(function (isConfirm) {
                if (isConfirm) {
                    sendRequest(request);
                }
            });
        }
        else {
            sendRequest(request);
        }
    }
    else {
        console.log('Validation failed, form not submitted');
    }
}

function sendRequest(request) {
    if (request["confirm"] || request["loading"]) {
        // show loading screen
        var screen = document.createElement('div');
        screen.className = 'loading-screen';
        var innerScreen = document.createElement('div');
        innerScreen.className = 'loading-bar';
        screen.appendChild(innerScreen);
        var token = document.getElementsByName('__RequestVerificationToken')[0];

        document.getElementsByTagName('body')[0].insertBefore(screen, token);
    }

    if (request["type"] != null && request["type"].toLowerCase() == "post") {
        var formData = request["data"] || new FormData();
        formData.set('__RequestVerificationToken', document.getElementsByName('__RequestVerificationToken')[0].value);
        request["data"] = formData;
    }

    var req = new XMLHttpRequest();
    req.open(request["type"], request["url"]);
    req.send(request["data"]);

    req.onload = function () {
        var resp = JSON.parse(this.response);

        if (request["select"] == null)
            request[resp.status](resp.message);
        else
            request[resp.status](resp.message, request["select"]);

        //request['afterSubmit'] = request['afterSubmit'] || function () { }
        //request['afterSubmit']();

        if (request["confirm"] || request["loading"]) {
            // remove loading screen
            document.getElementsByClassName('loading-screen')[0].remove();
        }
    }
}

