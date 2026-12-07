const fs = require("node:fs");
const path = require("node:path");
const target = path.join(__dirname, "../SistemaDeGestionEscolar/wwwroot/catalogo/fonts");
fs.mkdirSync(target, { recursive: true });
for (const [family, weights] of [["inter", [400, 500, 600, 700]], ["jetbrains-mono", [400, 500]]]) {
    const source = path.join(__dirname, "../node_modules/@fontsource", family);
    for (const weight of weights) {
        const file = `${family}-latin-${weight}-normal.woff2`;
        fs.copyFileSync(path.join(source, "files", file), path.join(target, file));
    }
    fs.copyFileSync(path.join(source, "LICENSE"), path.join(target, `${family}-LICENSE.txt`));
}
const symbols = path.join(__dirname, "../node_modules/@material-symbols/font-400");
fs.copyFileSync(path.join(symbols, "material-symbols-outlined.woff2"), path.join(target, "material-symbols-outlined.woff2"));
fs.copyFileSync(path.join(symbols, "LICENSE"), path.join(target, "material-symbols-LICENSE.txt"));
