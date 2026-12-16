// D:\webapi-study\WebApiStudy\wwwroot\ch28\answers\check.js
const fileInput = document.querySelector('#file');
const sendBtn = document.querySelector('#send');
const message = document.querySelector('#message');
const maxSize = 2 * 1024 * 1024;

// 练习 1：选完文件先在前端检查大小，太大就不让上传（后端仍然会再检查一次）
fileInput.addEventListener('change', () => {
  const file = fileInput.files[0];
  sendBtn.disabled = true;
  if (file === undefined) {
    message.textContent = '';
    return;
  }
  if (file.size > maxSize) {
    message.textContent = '图片不能超过 2 MB，当前 ' + (file.size / 1024 / 1024).toFixed(1) + ' MB';
    return;
  }
  message.textContent = '可以上传：' + file.name;
  sendBtn.disabled = false;
});

// 练习 2：不用 form，自己 new FormData() 再 append 文件
sendBtn.addEventListener('click', async () => {
  const data = new FormData();
  data.append('file', fileInput.files[0]);
  sendBtn.disabled = true;
  const response = await fetch('/api/products/2/image', { method: 'POST', body: data });
  if (!response.ok) {
    message.textContent = '上传失败，状态码 ' + response.status;
    sendBtn.disabled = false;
    return;
  }
  const result = await response.json();
  message.textContent = '上传成功：' + result.url;
});
