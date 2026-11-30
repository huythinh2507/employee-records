const PDFJS_URL = 'https://cdn.jsdelivr.net/npm/pdfjs-dist@6.5.438/build/pdf.min.mjs';
const PDFJS_WORKER_URL = 'https://cdn.jsdelivr.net/npm/pdfjs-dist@6.5.438/build/pdf.worker.min.mjs';
const TESSERACT_URL = 'https://cdn.jsdelivr.net/npm/tesseract.js@7.0.0/dist/tesseract.esm.min.js';

const TARGET_WIDTH = 2600;
const MIN_TEXT_LAYER_WORDS = 15;
const DARK_THRESHOLD = 170;
const GAP_TOLERANCE = 4;
const MIN_ROW_LINE_RATIO = 0.3;
const MIN_COLUMN_LINE_RATIO = 0.5;
const LINE_ERASE_HALF_WIDTH = 4;
const CELL_PADDING = 2;
const CROP_MARGIN = 12;
const MIN_CELL_INK = 0.003;
const PSM_AUTO = '3';
const PSM_BLOCK = '6';

let pdfjsPromise;
let ocrWorkerPromise;

function loadPdfJs() {
    pdfjsPromise ??= import(PDFJS_URL).then(pdfjs => {
        pdfjs.GlobalWorkerOptions.workerSrc = PDFJS_WORKER_URL;
        return pdfjs;
    });
    return pdfjsPromise;
}

function loadOcrWorker() {
    ocrWorkerPromise ??= import(TESSERACT_URL).then(module => {
        const tesseract = module.default ?? module;
        return tesseract.createWorker('vie', 1);
    });
    return ocrWorkerPromise;
}

export async function scanPdf(bytes, progress) {
    const pdfjs = await loadPdfJs();
    const loadingTask = pdfjs.getDocument({ data: bytes });
    const doc = await loadingTask.promise;
    const pages = [];
    try {
        for (let pageNumber = 1; pageNumber <= doc.numPages; pageNumber++) {
            await progress.invokeMethodAsync('Report', `Rendering page ${pageNumber} of ${doc.numPages}`);
            const page = await doc.getPage(pageNumber);
            const scale = Math.min(4, TARGET_WIDTH / page.getViewport({ scale: 1 }).width);
            const viewport = page.getViewport({ scale });
            const canvas = await renderPage(page, viewport);
            const context = canvas.getContext('2d', { willReadFrequently: true });
            const grid = detectGrid(context.getImageData(0, 0, canvas.width, canvas.height));

            let words = await textLayerWords(page, viewport, pdfjs);
            if (words.length < MIN_TEXT_LAYER_WORDS) {
                const report = text => progress.invokeMethodAsync('Report', `Reading text (OCR) on page ${pageNumber} of ${doc.numPages}: ${text}`);
                eraseGrid(context, grid);
                words = grid.columns.length >= 3
                    ? await ocrByCell(canvas, context, grid, report)
                    : await ocrRegion(canvas, 0, 0, canvas.width, canvas.height, PSM_AUTO);
            }

            pages.push({ pageNumber, words, columnLines: grid.columns, rowLines: grid.rows });
            page.cleanup();
        }
    } finally {
        await loadingTask.destroy();
    }
    return pages;
}

async function renderPage(page, viewport) {
    const canvas = document.createElement('canvas');
    canvas.width = Math.ceil(viewport.width);
    canvas.height = Math.ceil(viewport.height);
    const context = canvas.getContext('2d', { willReadFrequently: true });
    context.fillStyle = '#fff';
    context.fillRect(0, 0, canvas.width, canvas.height);
    await page.render({ canvas, canvasContext: context, viewport }).promise;
    return canvas;
}

async function textLayerWords(page, viewport, pdfjs) {
    const content = await page.getTextContent();
    const words = [];
    for (const item of content.items) {
        const text = item.str ?? '';
        if (!text.trim()) continue;

        const tx = pdfjs.Util.transform(viewport.transform, item.transform);
        const height = Math.hypot(tx[2], tx[3]);
        const width = item.width * viewport.scale;
        const x = tx[4];
        const baseline = tx[5];
        const charWidth = width / Math.max(text.length, 1);

        let offset = 0;
        for (const part of text.split(/(\s+)/)) {
            if (part.trim()) {
                words.push({
                    text: part,
                    x0: x + offset * charWidth,
                    y0: baseline - height,
                    x1: x + (offset + part.length) * charWidth,
                    y1: baseline,
                });
            }
            offset += part.length;
        }
    }
    return words;
}

async function ocrByCell(canvas, context, grid, report) {
    const words = [];
    const top = Math.floor(grid.rows[0]);
    if (top > 20) {
        await report('page heading');
        words.push(...await ocrRegion(canvas, 0, 0, canvas.width, top, PSM_AUTO));
    }

    const rowCount = grid.rows.length - 1;
    for (let r = 0; r < rowCount; r++) {
        await report(`table row ${r + 1} of ${rowCount}`);
        for (let c = 0; c < grid.columns.length - 1; c++) {
            const x = Math.ceil(grid.columns[c]) + CELL_PADDING;
            const y = Math.ceil(grid.rows[r]) + CELL_PADDING;
            const width = Math.floor(grid.columns[c + 1]) - CELL_PADDING - x;
            const height = Math.floor(grid.rows[r + 1]) - CELL_PADDING - y;
            if (width < 8 || height < 8 || inkRatio(context, x, y, width, height) < MIN_CELL_INK) continue;
            words.push(...await ocrRegion(canvas, x, y, width, height, PSM_BLOCK));
        }
    }
    return words;
}

async function ocrRegion(source, x, y, width, height, pageSegMode) {
    const crop = document.createElement('canvas');
    crop.width = width + CROP_MARGIN * 2;
    crop.height = height + CROP_MARGIN * 2;
    const context = crop.getContext('2d');
    context.fillStyle = '#fff';
    context.fillRect(0, 0, crop.width, crop.height);
    context.drawImage(source, x, y, width, height, CROP_MARGIN, CROP_MARGIN, width, height);

    const worker = await loadOcrWorker();
    await worker.setParameters({ tessedit_pageseg_mode: pageSegMode });
    const { data } = await worker.recognize(crop, {}, { blocks: true });

    const words = [];
    for (const block of data.blocks ?? []) {
        for (const paragraph of block.paragraphs ?? []) {
            for (const line of paragraph.lines ?? []) {
                for (const word of line.words ?? []) {
                    if (!/[\p{L}\p{N}]/u.test(word.text ?? '')) continue;
                    const box = word.bbox;
                    const dx = x - CROP_MARGIN;
                    const dy = y - CROP_MARGIN;
                    words.push({ text: word.text, x0: box.x0 + dx, y0: box.y0 + dy, x1: box.x1 + dx, y1: box.y1 + dy });
                }
            }
        }
    }
    return words;
}

function inkRatio(context, x, y, width, height) {
    const { data } = context.getImageData(x, y, width, height);
    let darkPixels = 0;
    for (let i = 0; i < data.length; i += 4) {
        if (data[i] * 0.299 + data[i + 1] * 0.587 + data[i + 2] * 0.114 < DARK_THRESHOLD) darkPixels++;
    }
    return darkPixels / (width * height);
}

function detectGrid(image) {
    const { width, height, data } = image;
    const dark = new Uint8Array(width * height);
    for (let i = 0; i < dark.length; i++) {
        const luminance = data[i * 4] * 0.299 + data[i * 4 + 1] * 0.587 + data[i * 4 + 2] * 0.114;
        dark[i] = luminance < DARK_THRESHOLD ? 1 : 0;
    }

    const isDark = (x, y) => dark[y * width + x] === 1;

    const rowCandidates = [];
    for (let y = 1; y < height - 1; y++) {
        const run = longestRun(width, x => isDark(x, y - 1) || isDark(x, y) || isDark(x, y + 1));
        if (run.length >= width * MIN_ROW_LINE_RATIO) rowCandidates.push({ pos: y, start: run.start, end: run.end });
    }
    const rows = cluster(rowCandidates);
    if (rows.length < 2) return { rows: [], columns: [] };

    const top = Math.max(0, Math.floor(rows[0].pos) - 6);
    const bottom = Math.min(height - 1, Math.ceil(rows[rows.length - 1].pos) + 6);
    const left = Math.max(1, Math.min(...rows.map(r => r.start)) - 6);
    const right = Math.min(width - 2, Math.max(...rows.map(r => r.end)) + 6);
    const minColumn = (bottom - top) * MIN_COLUMN_LINE_RATIO;

    const columnCandidates = [];
    for (let x = left; x <= right; x++) {
        const run = longestRun(bottom - top + 1, i => isDark(x - 1, top + i) || isDark(x, top + i) || isDark(x + 1, top + i));
        if (run.length >= minColumn) columnCandidates.push({ pos: x, start: top + run.start, end: top + run.end });
    }
    const columns = cluster(columnCandidates);

    return {
        rows: rows.map(r => r.pos),
        columns: columns.map(c => c.pos),
        bounds: { top, bottom, left, right },
    };
}

function longestRun(length, isDarkAt) {
    let best = { length: 0, start: 0, end: 0 };
    let start = -1;
    let lastDark = -1;
    for (let i = 0; i < length; i++) {
        if (!isDarkAt(i)) continue;
        if (start < 0 || i - lastDark > GAP_TOLERANCE + 1) start = i;
        lastDark = i;
        const runLength = lastDark - start + 1;
        if (runLength > best.length) best = { length: runLength, start, end: lastDark };
    }
    return best;
}

function cluster(candidates) {
    const groups = [];
    for (const candidate of candidates) {
        const group = groups[groups.length - 1];
        if (group && candidate.pos - group.last <= 10) {
            group.items.push(candidate);
            group.last = candidate.pos;
        } else {
            groups.push({ items: [candidate], last: candidate.pos });
        }
    }
    return groups.map(g => ({
        pos: g.items.reduce((sum, c) => sum + c.pos, 0) / g.items.length,
        start: Math.min(...g.items.map(c => c.start)),
        end: Math.max(...g.items.map(c => c.end)),
    }));
}

function eraseGrid(context, grid) {
    if (!grid.bounds) return;
    const { top, bottom, left, right } = grid.bounds;
    const w = LINE_ERASE_HALF_WIDTH;
    context.fillStyle = '#fff';
    for (const y of grid.rows) context.fillRect(left, y - w, right - left, w * 2);
    for (const x of grid.columns) context.fillRect(x - w, top, w * 2, bottom - top);
}
