// D:\webapi-study\WebApiStudy\wwwroot\ch28\app.js
const form = document.querySelector('#upload');
const fileInput = document.querySelector('#file');
const info = document.querySelector('#info');
const preview = document.querySelector('#preview');
const message = document.querySelector('#message');

// 1. 选了文件：input.files 是一个文件列表，files[0] 是第一个文件（File 对象）
fileInput.addEventListener('change', () => {
  const file = fileInput.files[0];
  if (file === undefined) {
    info.textContent = '';
    preview.hidden = true;
    return;
  }
  info.textContent = file.name + '，' + Math.round(file.size / 1024) + ' KB，类型 ' + file.type;

  // 2. 本地预览：给这个文件生成一个临时地址，不用先上传
  preview.src = URL.createObjectURL(file);
  preview.hidden = false;
});

// 3. 上传：FormData 里放进文件，作为 fetch 的 body
form.addEventListener('submit', async (event) => {
  event.preventDefault();
  const data = new FormData(form);      // 包含 id 和 file 两项
  const id = data.get('id');

  message.textContent = '上传中……';
  const response = await fetch('/api/products/' + id + '/image', {
    method: 'POST',
    // 不要写 Content-Type：浏览器会自动设置成 multipart/form-data 并带上分隔符
    body: data,
  });

  if (response.status === 400) {
    const problem = await response.json();
    message.textContent = '上传失败：' + problem.errors.file.join('；');
    return;
  }
  if (!response.ok) {
    message.textContent = '上传失败，状态码 ' + response.status;
    return;
  }
  const result = await response.json();
  message.textContent = '上传成功：' + result.url + '（' + result.size + ' 字节）';
  const uploaded = document.querySelector('#uploaded');
  uploaded.src = result.url;
  uploaded.hidden = false;
});
