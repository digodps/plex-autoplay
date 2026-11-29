export type Marker = {
  ratingKey: string;
  kind: 'intro' | 'credits';
  startMs: number;
  endMs: number;
  origin: 'detected' | 'custom';
};

export const markersFixtures: Marker[] = [
  // Breaking Bad - Pilot (1000)
  { ratingKey: '1000', kind: 'intro', startMs: 0, endMs: 90000, origin: 'detected' },
  { ratingKey: '1000', kind: 'credits', startMs: 2700000, endMs: 2760000, origin: 'detected' },
  { ratingKey: '1001', kind: 'intro', startMs: 0, endMs: 80000, origin: 'detected' },
  { ratingKey: '1001', kind: 'credits', startMs: 2600000, endMs: 2660000, origin: 'custom' },

  // The Office - Pilot (1010)
  { ratingKey: '1010', kind: 'intro', startMs: 0, endMs: 75000, origin: 'detected' },
  { ratingKey: '1010', kind: 'credits', startMs: 1350000, endMs: 1410000, origin: 'detected' },
  { ratingKey: '1011', kind: 'intro', startMs: 0, endMs: 70000, origin: 'detected' },
  { ratingKey: '1011', kind: 'credits', startMs: 1320000, endMs: 1380000, origin: 'custom' },

  // Stranger Things (1020)
  { ratingKey: '1020', kind: 'intro', startMs: 0, endMs: 95000, origin: 'detected' },
  { ratingKey: '1020', kind: 'credits', startMs: 3000000, endMs: 3060000, origin: 'detected' },
  { ratingKey: '1021', kind: 'intro', startMs: 0, endMs: 90000, origin: 'detected' },
  { ratingKey: '1021', kind: 'credits', startMs: 2950000, endMs: 3010000, origin: 'custom' },

  // Attack on Titan (2000)
  { ratingKey: '2000', kind: 'intro', startMs: 0, endMs: 90000, origin: 'detected' },
  { ratingKey: '2000', kind: 'credits', startMs: 1400000, endMs: 1460000, origin: 'detected' },
  { ratingKey: '2001', kind: 'intro', startMs: 0, endMs: 85000, origin: 'detected' },
  { ratingKey: '2001', kind: 'credits', startMs: 1380000, endMs: 1440000, origin: 'custom' },
];