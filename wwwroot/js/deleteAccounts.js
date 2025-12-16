const formSection = document.getElementById('deleteFormSection');
const userForm = document.getElementById('userActionForm');
const selectedUserId = document.getElementById('selectedUserId');

document.querySelectorAll('.showFormBtn').forEach(btn => {
    btn.addEventListener('click', () => {
        selectedUserId.value = btn.dataset.id;
        userForm.style.display = 'block';
    });
});

// Cancel button
document.getElementById('cancelEditBtn1').addEventListener('click', () => {
    location.reload();

});

document.getElementById('deleteUserBtn').addEventListener('click', () => {
    userForm.action = '/Admin/DeleteAccount';
});

document.getElementById('blacklistUserBtn').addEventListener('click', () => {
    userForm.action = '/Admin/BlacklistUser';
});
