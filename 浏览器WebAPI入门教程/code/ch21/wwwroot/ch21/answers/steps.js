// D:\webapi-study\WebApiStudy\wwwroot\ch21\answers\steps.js
const log = document.querySelector('#log');
function record(text) {
  const li = document.createElement('li');
  li.textContent = text;
  log.append(li);
}

// 练习 1：wait(ms) 返回一个 Promise，ms 毫秒后成功
function wait(ms) {
  return new Promise((resolve) => {
    setTimeout(resolve, ms);
  });
}

// 某个审批人审批：等 500 毫秒；rejectIt 为 true 时失败
function approve(name, rejectIt) {
  return new Promise((resolve, reject) => {
    setTimeout(() => {
      if (rejectIt) {
        reject(new Error(name + '驳回'));
      } else {
        resolve(name + '通过');
      }
    }, 500);
  });
}

// 练习 2：按顺序等三个审批，任何一步失败就停止并显示原因
document.querySelector('#run').addEventListener('click', async () => {
  log.replaceChildren();
  const btn = document.querySelector('#run');
  btn.disabled = true;
  try {
    record('提交申请');
    await wait(300);
    record(await approve('经理', false));
    record(await approve('财务', document.querySelector('#reject').checked));
    record(await approve('总经理', false));
    record('审批完成');
  } catch (error) {
    record('审批终止：' + error.message);
  } finally {
    // finally：不管成功还是失败，最后都会运行
    btn.disabled = false;
  }
});
