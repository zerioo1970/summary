import { execSync } from 'node:child_process';
console.log(execSync('curl -s -v http://localhost:5080/api/products/2 2>&1').toString());
