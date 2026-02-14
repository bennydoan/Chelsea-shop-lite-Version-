var dataTable1;
$(document).ready(function () {

    if ($.fn.DataTable.isDataTable('#companyTable')) {
        $('#companyTable').DataTable().clear().destroy();
    }
    dataTable1 = $('#userTable').DataTable({
        ajax: {
            url: '/Admin/User/GetAll',
            type: 'GET',
            dataSrc: 'data'
        },
        columns: [
            { data: 'name', "width": "20%" },
            { data: 'email', "width": "20%" },
            { data: 'phoneNumber', "width": "10%" },
            { data: 'role', "width": "10%" }
            
        ]
    });
});

