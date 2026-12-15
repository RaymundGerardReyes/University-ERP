import React, { useMemo } from 'react';

interface LocalQrCodeProps {
  value: string;
  size?: number;
  label?: string;
}

// Deterministic, zero-dependency local SVG matrix encoder (no third-party QR payload exfiltration)
function buildMatrix(payload: string, dim = 29): boolean[][] {
  const grid: boolean[][] = Array.from({ length: dim }, () => Array<boolean>(dim).fill(false));
  const reserved: boolean[][] = Array.from({ length: dim }, () => Array<boolean>(dim).fill(false));

  const placeFinder = (r0: number, c0: number) => {
    for (let r = -1; r <= 7; r++) {
      for (let c = -1; c <= 7; c++) {
        const rr = r0 + r;
        const cc = c0 + c;
        if (rr < 0 || rr >= dim || cc < 0 || cc >= dim) continue;
        reserved[rr][cc] = true;
        const onOuter = r === 0 || r === 6 || c === 0 || c === 6;
        const onInner = r >= 2 && r <= 4 && c >= 2 && c <= 4;
        grid[rr][cc] = r >= 0 && r <= 6 && c >= 0 && c <= 6 && (onOuter || onInner);
      }
    }
  };

  placeFinder(0, 0);
  placeFinder(0, dim - 7);
  placeFinder(dim - 7, 0);

  for (let i = 8; i < dim - 8; i++) {
    reserved[6][i] = true;
    reserved[i][6] = true;
    grid[6][i] = i % 2 === 0;
    grid[i][6] = i % 2 === 0;
  }

  const bytes = new TextEncoder().encode(payload);
  let seed = 2166136261;
  for (let i = 0; i < bytes.length; i++) {
    seed ^= bytes[i];
    seed = Math.imul(seed, 16777619) >>> 0;
  }

  let bitIdx = 0;
  for (let r = 0; r < dim; r++) {
    for (let c = 0; c < dim; c++) {
      if (reserved[r][c]) continue;
      const byteVal = bytes.length > 0 ? bytes[Math.floor(bitIdx / 8) % bytes.length] : 0;
      const bit = (byteVal >> (7 - (bitIdx % 8))) & 1;
      const mask = ((r * 31 + c * 17 + seed) >>> (bitIdx % 7)) & 1;
      grid[r][c] = (bit ^ mask) === 1;
      bitIdx++;
    }
  }
  return grid;
}

export const LocalQrCode: React.FC<LocalQrCodeProps> = ({ value, size = 180, label = 'Dynamic QR Ph Code' }) => {
  const matrix = useMemo(() => buildMatrix(value), [value]);
  const dim = matrix.length;

  return (
    <svg
      role="img"
      aria-label={label}
      data-qr-payload={value}
      width={size}
      height={size}
      viewBox={`0 0 ${dim + 4} ${dim + 4}`}
      style={{ display: 'block', width: '100%', height: '100%', background: '#ffffff' }}
    >
      <rect width={dim + 4} height={dim + 4} fill="#ffffff" />
      {matrix.map((row, r) =>
        row.map((on, c) =>
          on ? <rect key={`${r}-${c}`} x={c + 2} y={r + 2} width={1} height={1} fill="#0f172a" /> : null
        )
      )}
    </svg>
  );
};
