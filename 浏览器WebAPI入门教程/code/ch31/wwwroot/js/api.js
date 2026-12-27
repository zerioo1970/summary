// D:\webapi-study\WebApiStudy\wwwroot\js\api.js
// 所有页面共用的接口调用函数。用法：
//   const products = await api('/api/products');
//   const saved = await api('/api/products', { method: 'POST', body: { name: '探头 A' } });
// 失败时抛出 Error，error.message 是给用户看的中文提示，error.status 是状态码（网络错误时为 0），
// error.errors 是后端返回的字段错误 { 字段: [错误] }（没有时为 {}）

export async function api(path, { method = 'GET', body, timeout = 10000, signal } = {}) {
  const options = { method: method, headers: {} };

  // 请求体：FormData（上传文件）原样发送，浏览器自己设 Content-Type；其他的当成 JSON
  if (body instanceof FormData) {
    options.body = body;
  } else if (body !== undefined) {
    options.headers['Content-Type'] = 'application/json';
    options.body = JSON.stringify(body);
  }

  // 超时，以及调用者传进来的取消信号（第 29 章）
  const signals = [AbortSignal.timeout(timeout)];
  if (signal !== undefined) {
    signals.push(signal);
  }
  options.signal = AbortSignal.any(signals);

  let response;
  try {
    response = await fetch(path, options);
  } catch (error) {
    // 被调用者取消的，原样抛出，调用者自己判断 error.name === 'AbortError'
    if (error.name === 'AbortError') {
      throw error;
    }
    throw makeError(error.name === 'TimeoutError' ? '请求超时，请稍后重试' : '网络连接失败，请检查网络', 0);
  }

  if (response.status === 204) {
    return null;                                  // 成功但没有内容（DELETE）
  }

  const isJson = (response.headers.get('Content-Type') ?? '').includes('json');
  const data = isJson ? await response.json() : await response.text();

  if (!response.ok) {
    throw makeError(describe(response.status, data), response.status, data?.errors);
  }
  return data;
}

function makeError(message, status, errors) {
  const error = new Error(message);
  error.status = status;
  error.errors = errors ?? {};
  return error;
}

// 按状态码给出给用户看的提示（第 25 章）
function describe(status, data) {
  if (status === 400) {
    return data?.title === undefined ? '提交的数据有误' : '请按提示修改';
  }
  if (status === 401) {
    return '登录已过期，请重新登录';
  }
  if (status === 403) {
    return '没有权限进行这个操作';
  }
  if (status === 404) {
    return '找不到要操作的数据，可能已被删除';
  }
  if (status >= 500) {
    return '服务器出错了，请稍后重试';
  }
  return '请求失败，状态码 ' + status;
}
