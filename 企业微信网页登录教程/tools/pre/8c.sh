sed -i 's/text = (await res.json()).message;/text = await res.json().message;/' wwwroot/index.html
