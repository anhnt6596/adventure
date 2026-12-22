// Where a model's file goes in the game: the folders of ModelKey.cs, read from it so there is one table.
const fs = require('fs'), path = require('path');
const GAME = path.resolve(__dirname, '..', '..', 'Assets', '_Project');
const FOLDERS = [...fs.readFileSync(path.join(GAME, 'Script', 'Art', 'ModelKey.cs'), 'utf8').matchAll(/\{ "(\w*)", "(\w+)" \}/g)];
if (!FOLDERS.length || FOLDERS[FOLDERS.length - 1][1]) throw new Error('ModelKey.cs: no table of folders ending in the "" line');

// file: the name with its extension.
exports.modelPath = file => {
  const folder = path.join(GAME, 'Resources', 'Models', FOLDERS.find(row => file.startsWith(row[1]))[2]);
  fs.mkdirSync(folder, { recursive: true });
  return path.join(folder, file);
};
