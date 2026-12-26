import { copyFileSync, cpSync } from 'node:fs';

const shared = '../src/Vizora.Charts.Web/wwwroot';
copyFileSync(shared + '/vizora.js', 'charts/dist/vizora.js');
cpSync(shared + '/vendor', 'charts/dist/vendor', { recursive: true });
