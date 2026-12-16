// D:\webapi-study\WebApiStudy\wwwroot\js\storage.js
// 在 localStorage 里存取对象。读的时候任何问题（没存过、被改坏、少了字段）都回退到默认值，绝不报错

// 存：对象 → JSON 字符串
export function saveJson(key, value) {
  try {
    localStorage.setItem(key, JSON.stringify(value));
  } catch (error) {
    // 容量满了等情况：设置存不下不影响页面使用，记一条日志就行
    console.warn('保存失败：', key, error.message);
  }
}

// 取：JSON 字符串 → 对象，并用默认值补齐缺少的字段
export function loadJson(key, defaults) {
  const text = localStorage.getItem(key);
  if (text === null) {
    return { ...defaults };                 // 从来没存过
  }
  try {
    const saved = JSON.parse(text);
    // 存的不是对象（被手动改成了数字、数组等），当成没存过
    if (typeof saved !== 'object' || saved === null || Array.isArray(saved)) {
      return { ...defaults };
    }
    // 先放默认值，再用存的值覆盖：旧版本存的数据缺了新字段，也会有默认值
    return { ...defaults, ...saved };
  } catch (error) {
    console.warn('读取失败，使用默认值：', key, error.message);
    return { ...defaults };
  }
}
