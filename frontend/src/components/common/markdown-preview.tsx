"use client";

import React from "react";

interface MarkdownPreviewProps {
  content: string;
  className?: string;
}

function isSafeUrl(url: string): boolean {
  const trimmed = url.trim().toLowerCase();
  return (
    trimmed.startsWith("http://") ||
    trimmed.startsWith("https://") ||
    trimmed.startsWith("mailto:") ||
    trimmed.startsWith("/") ||
    trimmed.startsWith("#")
  );
}

/**
 * Pure React inline markdown tokenizer (no dangerouslySetInnerHTML).
 * Supports inline code, links, bold, italic, and strikethrough.
 */
function renderInline(text: string, keyPrefix = "inl"): React.ReactNode[] {
  const nodes: React.ReactNode[] = [];
  const tokenRegex =
    /(`[^`]+`|\[[^\]]+\]\([^)]+\)|\*\*[^*]+\*\*|__[^_]+__|~~[^~]+~~|\*[^*\n]+\*|_[^_\n]+_)/g;

  let lastIndex = 0;
  let match: RegExpExecArray | null;
  let idx = 0;

  while ((match = tokenRegex.exec(text)) !== null) {
    if (match.index > lastIndex) {
      nodes.push(text.slice(lastIndex, match.index));
    }

    const token = match[0];
    const key = `${keyPrefix}-${idx++}`;

    if (token.startsWith("`") && token.endsWith("`")) {
      nodes.push(
        <code
          key={key}
          className="rounded-md bg-gray-100 px-1.5 py-0.5 font-mono text-[12px] text-rose-600 dark:bg-gray-800 dark:text-rose-300"
        >
          {token.slice(1, -1)}
        </code>
      );
    } else if (token.startsWith("[")) {
      const linkMatch = /^\[([^\]]+)\]\(([^)]+)\)$/.exec(token);
      if (linkMatch && isSafeUrl(linkMatch[2])) {
        nodes.push(
          <a
            key={key}
            href={linkMatch[2]}
            target="_blank"
            rel="noopener noreferrer"
            className="font-medium text-indigo-600 underline decoration-indigo-300 underline-offset-2 hover:text-indigo-700 dark:text-indigo-400 dark:hover:text-indigo-300"
          >
            {renderInline(linkMatch[1], `${key}-lnk`)}
          </a>
        );
      } else {
        nodes.push(token);
      }
    } else if (
      (token.startsWith("**") && token.endsWith("**")) ||
      (token.startsWith("__") && token.endsWith("__"))
    ) {
      nodes.push(
        <strong key={key} className="font-bold text-gray-900 dark:text-white">
          {renderInline(token.slice(2, -2), `${key}-b`)}
        </strong>
      );
    } else if (token.startsWith("~~") && token.endsWith("~~")) {
      nodes.push(
        <del key={key} className="text-gray-400 line-through">
          {renderInline(token.slice(2, -2), `${key}-s`)}
        </del>
      );
    } else if (
      (token.startsWith("*") && token.endsWith("*")) ||
      (token.startsWith("_") && token.endsWith("_"))
    ) {
      nodes.push(
        <em key={key} className="italic">
          {renderInline(token.slice(1, -1), `${key}-i`)}
        </em>
      );
    } else {
      nodes.push(token);
    }

    lastIndex = tokenRegex.lastIndex;
  }

  if (lastIndex < text.length) {
    nodes.push(text.slice(lastIndex));
  }

  return nodes;
}

function parseTableCells(row: string): string[] {
  const cleaned = row.trim().replace(/^\|/, "").replace(/\|$/, "");
  return cleaned.split("|").map((cell) => cell.trim());
}

function isTableSeparator(line: string): boolean {
  const trimmed = line.trim();
  if (!trimmed.includes("|") && !trimmed.includes("-")) return false;
  const cells = parseTableCells(trimmed);
  return cells.length > 0 && cells.every((c) => /^:?-{3,}:?$/.test(c));
}

export function MarkdownPreview({ content, className = "" }: MarkdownPreviewProps) {
  const lines = content.replace(/\r\n/g, "\n").split("\n");
  const blocks: React.ReactNode[] = [];
  let i = 0;
  let blockKey = 0;

  while (i < lines.length) {
    const line = lines[i];
    const trimmed = line.trim();

    if (!trimmed) {
      i++;
      continue;
    }

    // 1. Fenced code block (```)
    if (trimmed.startsWith("```")) {
      const lang = trimmed.slice(3).trim();
      const codeLines: string[] = [];
      i++;
      while (i < lines.length && !lines[i].trim().startsWith("```")) {
        codeLines.push(lines[i]);
        i++;
      }
      if (i < lines.length) i++;

      blocks.push(
        <div
          key={`blk-${blockKey++}`}
          className="my-3 overflow-hidden rounded-xl border border-gray-800 bg-gray-950 shadow-xs"
        >
          {lang && (
            <div className="border-b border-gray-800 bg-gray-900 px-3.5 py-1.5 font-mono text-[10px] font-semibold uppercase tracking-wider text-gray-400">
              {lang}
            </div>
          )}
          <pre className="overflow-x-auto p-3.5 font-mono text-xs leading-relaxed text-emerald-300">
            <code>{codeLines.join("\n")}</code>
          </pre>
        </div>
      );
      continue;
    }

    // 2. Headings (# - ######)
    const headingMatch = /^(#{1,6})\s+(.+)$/.exec(trimmed);
    if (headingMatch) {
      const level = headingMatch[1].length;
      const headingContent = renderInline(headingMatch[2], `h-${blockKey}`);
      const k = `blk-${blockKey++}`;
      if (level === 1) {
        blocks.push(
          <h1
            key={k}
            className="mt-5 mb-3 border-b border-gray-200 pb-2 text-2xl font-extrabold tracking-tight text-gray-900 first:mt-0 dark:border-gray-800 dark:text-white"
          >
            {headingContent}
          </h1>
        );
      } else if (level === 2) {
        blocks.push(
          <h2
            key={k}
            className="mt-5 mb-2.5 border-b border-gray-100 pb-1.5 text-xl font-bold text-gray-900 first:mt-0 dark:border-gray-800 dark:text-white"
          >
            {headingContent}
          </h2>
        );
      } else if (level === 3) {
        blocks.push(
          <h3 key={k} className="mt-4 mb-2 text-lg font-bold text-gray-900 dark:text-white">
            {headingContent}
          </h3>
        );
      } else if (level === 4) {
        blocks.push(
          <h4 key={k} className="mt-3.5 mb-1.5 text-base font-bold text-gray-800 dark:text-gray-100">
            {headingContent}
          </h4>
        );
      } else {
        blocks.push(
          <h5 key={k} className="mt-3 mb-1 text-sm font-bold uppercase tracking-wide text-gray-600 dark:text-gray-300">
            {headingContent}
          </h5>
        );
      }
      i++;
      continue;
    }

    // 3. Horizontal rule
    if (/^(-{3,}|\*{3,}|_{3,})$/.test(trimmed)) {
      blocks.push(<hr key={`blk-${blockKey++}`} className="my-5 border-gray-200 dark:border-gray-800" />);
      i++;
      continue;
    }

    // 4. Table
    if (trimmed.includes("|") && i + 1 < lines.length && isTableSeparator(lines[i + 1])) {
      const headers = parseTableCells(trimmed);
      i += 2;
      const rows: string[][] = [];
      while (i < lines.length && lines[i].trim().includes("|") && lines[i].trim() !== "") {
        rows.push(parseTableCells(lines[i]));
        i++;
      }

      blocks.push(
        <div
          key={`blk-${blockKey++}`}
          className="my-4 overflow-x-auto rounded-xl border border-gray-200 dark:border-gray-800"
        >
          <table className="w-full border-collapse text-left text-xs">
            <thead>
              <tr className="border-b border-gray-200 bg-gray-50 dark:border-gray-800 dark:bg-gray-800/70">
                {headers.map((h, hIdx) => (
                  <th key={hIdx} className="px-3.5 py-2.5 font-bold text-gray-800 dark:text-gray-100">
                    {renderInline(h, `th-${blockKey}-${hIdx}`)}
                  </th>
                ))}
              </tr>
            </thead>
            <tbody className="divide-y divide-gray-100 dark:divide-gray-800">
              {rows.map((row, rIdx) => (
                <tr key={rIdx} className="hover:bg-gray-50/70 dark:hover:bg-gray-800/40">
                  {headers.map((_, cIdx) => (
                    <td key={cIdx} className="px-3.5 py-2 text-gray-700 dark:text-gray-300">
                      {renderInline(row[cIdx] ?? "", `td-${blockKey}-${rIdx}-${cIdx}`)}
                    </td>
                  ))}
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      );
      continue;
    }

    // 5. Blockquote (> ...)
    if (trimmed.startsWith(">")) {
      const quoteLines: string[] = [];
      while (i < lines.length && lines[i].trim().startsWith(">")) {
        quoteLines.push(lines[i].trim().replace(/^>\s?/, ""));
        i++;
      }
      blocks.push(
        <blockquote
          key={`blk-${blockKey++}`}
          className="my-3 rounded-r-xl border-l-4 border-indigo-500 bg-indigo-50/50 px-4 py-2.5 text-sm italic text-gray-700 dark:border-indigo-400 dark:bg-indigo-950/30 dark:text-gray-300"
        >
          {quoteLines.map((ql, qIdx) => (
            <p key={qIdx} className={qIdx > 0 ? "mt-1.5" : ""}>
              {renderInline(ql, `bq-${blockKey}-${qIdx}`)}
            </p>
          ))}
        </blockquote>
      );
      continue;
    }

    // 6. Unordered List (- / * / + or task checkbox)
    if (/^[-*+]\s+/.test(trimmed)) {
      const items: { text: string; checked?: boolean }[] = [];
      while (i < lines.length && /^[-*+]\s+/.test(lines[i].trim())) {
        const rawItem = lines[i].trim().replace(/^[-*+]\s+/, "");
        const checkMatch = /^\[( |x|X)\]\s+(.*)$/.exec(rawItem);
        if (checkMatch) {
          items.push({
            checked: checkMatch[1].toLowerCase() === "x",
            text: checkMatch[2],
          });
        } else {
          items.push({ text: rawItem });
        }
        i++;
      }

      blocks.push(
        <ul key={`blk-${blockKey++}`} className="my-3 space-y-1.5 pl-5 text-sm text-gray-700 dark:text-gray-300 list-disc">
          {items.map((item, liIdx) => (
            <li key={liIdx} className={item.checked !== undefined ? "list-none -ml-4 flex items-start gap-2" : "leading-relaxed"}>
              {item.checked !== undefined && (
                <input
                  type="checkbox"
                  checked={item.checked}
                  readOnly
                  className="mt-1 h-3.5 w-3.5 rounded border-gray-300 text-indigo-600"
                />
              )}
              <span>{renderInline(item.text, `ul-${blockKey}-${liIdx}`)}</span>
            </li>
          ))}
        </ul>
      );
      continue;
    }

    // 7. Ordered List (1. 2. ...)
    if (/^\d+\.\s+/.test(trimmed)) {
      const items: string[] = [];
      while (i < lines.length && /^\d+\.\s+/.test(lines[i].trim())) {
        items.push(lines[i].trim().replace(/^\d+\.\s+/, ""));
        i++;
      }

      blocks.push(
        <ol key={`blk-${blockKey++}`} className="my-3 space-y-1.5 pl-5 text-sm text-gray-700 dark:text-gray-300 list-decimal">
          {items.map((item, liIdx) => (
            <li key={liIdx} className="leading-relaxed">
              {renderInline(item, `ol-${blockKey}-${liIdx}`)}
            </li>
          ))}
        </ol>
      );
      continue;
    }

    // 8. Standalone Image line ![alt](url)
    const imgMatch = /^!\[([^\]]*)\]\(([^)]+)\)$/.exec(trimmed);
    if (imgMatch && isSafeUrl(imgMatch[2])) {
      blocks.push(
        <div key={`blk-${blockKey++}`} className="my-4">
          <img
            src={imgMatch[2]}
            alt={imgMatch[1] || "Gambar Markdown"}
            className="max-h-96 rounded-xl border border-gray-200 object-contain shadow-xs dark:border-gray-800"
          />
        </div>
      );
      i++;
      continue;
    }

    // 9. Paragraph (collect contiguous plain lines)
    const paraLines: string[] = [];
    while (
      i < lines.length &&
      lines[i].trim() !== "" &&
      !lines[i].trim().startsWith("```") &&
      !/^(#{1,6})\s+/.test(lines[i].trim()) &&
      !/^(-{3,}|\*{3,}|_{3,})$/.test(lines[i].trim()) &&
      !lines[i].trim().startsWith(">") &&
      !/^[-*+]\s+/.test(lines[i].trim()) &&
      !/^\d+\.\s+/.test(lines[i].trim())
    ) {
      paraLines.push(lines[i].trim());
      i++;
    }

    blocks.push(
      <p key={`blk-${blockKey++}`} className="my-2.5 text-sm leading-relaxed text-gray-700 dark:text-gray-300">
        {renderInline(paraLines.join(" "), `p-${blockKey}`)}
      </p>
    );
  }

  return (
    <div className={`prose-sm max-w-none ${className}`}>
      {blocks.length > 0 ? (
        blocks
      ) : (
        <p className="text-xs italic text-gray-400">Dokumen Markdown kosong.</p>
      )}
    </div>
  );
}
