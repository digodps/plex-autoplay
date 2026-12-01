const http = require('http');

const server = http.createServer((req, res) => {
  // Enable CORS
  res.setHeader('Access-Control-Allow-Origin', '*');
  res.setHeader('Access-Control-Allow-Methods', 'GET, POST, OPTIONS');
  res.setHeader('Access-Control-Allow-Headers', 'Content-Type, Authorization, X-Plex-Token');
  
  if (req.method === 'OPTIONS') {
    res.writeHead(204);
    res.end();
    return;
  }

  const url = new URL(req.url, `http://localhost:32400`);
  const path = url.pathname;

  // Mock responses for Plex API endpoints
  // /identity: o backend (PlexResponseParser.ParseIdentity) espera o XML
  // real do Plex (<MediaContainer machineIdentifier=... version=...>),
  // não JSON.
  if (path === '/identity') {
    res.writeHead(200, { 'Content-Type': 'application/xml' });
    res.end(
      '<?xml version="1.0" encoding="UTF-8"?>\n' +
      '<MediaContainer size="0" machineIdentifier="mock-machine-id" friendlyName="Mock Plex Server" version="1.40.0.7899"></MediaContainer>'
    );
    return;
  }

  if (path === '/library/sections') {
    res.writeHead(200, { 'Content-Type': 'application/json' });
    res.end(JSON.stringify({
      MediaContainer: {
        Directory: [
          { key: '1', title: 'TV Shows', type: 'show', agent: 'com.plexapp.agents.thetvdb', updatedAt: Math.floor(Date.now() / 1000) },
          { key: '2', title: 'Movies', type: 'movie', agent: 'com.plexapp.agents.themoviedb', updatedAt: Math.floor(Date.now() / 1000) },
        ],
      },
    }));
    return;
  }

  if (path.startsWith('/library/sections/') && path.endsWith('/all')) {
    const sectionId = path.split('/')[3];
    let items = [];
    if (sectionId === '1') {
      items = [
        { ratingKey: '100', key: '100', title: 'Test Series 1', summary: 'Summary 1', thumb: '/thumb1.jpg', type: 'show', Genre: [{ tag: 'Action' }] },
        { ratingKey: '101', key: '101', title: 'Test Series 2', summary: 'Summary 2', thumb: '/thumb2.jpg', type: 'show', Genre: [{ tag: 'Drama' }] },
      ];
    } else if (sectionId === '2') {
      items = [
        { ratingKey: '200', key: '200', title: 'Test Movie 1', summary: 'Movie Summary 1', thumb: '/thumb3.jpg', type: 'movie', Genre: [{ tag: 'Sci-Fi' }] },
      ];
    }
    res.writeHead(200, { 'Content-Type': 'application/json' });
    res.end(JSON.stringify({ MediaContainer: { Metadata: items } }));
    return;
  }

  if (path.startsWith('/library/metadata/')) {
    const ratingKey = path.split('/').pop();
    let item = null;
    if (ratingKey === '100') {
      item = { ratingKey: '100', key: '100', title: 'Test Series 1', summary: 'Summary 1', thumb: '/thumb1.jpg', type: 'show', Genre: [{ tag: 'Action' }] };
    } else if (ratingKey === '101') {
      item = { ratingKey: '101', key: '101', title: 'Test Series 2', summary: 'Summary 2', thumb: '/thumb2.jpg', type: 'show', Genre: [{ tag: 'Drama' }] };
    } else if (ratingKey === '200') {
      item = { ratingKey: '200', key: '200', title: 'Test Movie 1', summary: 'Movie Summary 1', thumb: '/thumb3.jpg', type: 'movie', Genre: [{ tag: 'Sci-Fi' }] };
    }
    if (item) {
      res.writeHead(200, { 'Content-Type': 'application/json' });
      res.end(JSON.stringify({ MediaContainer: { Metadata: [item] } }));
      return;
    }
  }

  if (path.startsWith('/library/metadata/') && path.includes('/children')) {
    const parentKey = path.split('/')[3];
    let episodes = [];
    if (parentKey === '100') {
      episodes = [
        { ratingKey: '1001', key: '1001', parentRatingKey: '100', title: 'Episode 1', summary: 'Ep 1 Summary', thumb: '/ep1.jpg', type: 'episode', index: 1, parentIndex: 1, duration: 2700000, viewOffset: 0, lastViewedAt: 0 },
        { ratingKey: '1002', key: '1002', parentRatingKey: '100', title: 'Episode 2', summary: 'Ep 2 Summary', thumb: '/ep2.jpg', type: 'episode', index: 2, parentIndex: 1, duration: 2700000, viewOffset: 0, lastViewedAt: 0 },
      ];
    } else if (parentKey === '101') {
      episodes = [
        { ratingKey: '1011', key: '1011', parentRatingKey: '101', title: 'Episode 1', summary: 'Ep 1 Summary', thumb: '/ep1.jpg', type: 'episode', index: 1, parentIndex: 1, duration: 2700000, viewOffset: 0, lastViewedAt: 0 },
      ];
    }
    res.writeHead(200, { 'Content-Type': 'application/json' });
    res.end(JSON.stringify({ MediaContainer: { Metadata: episodes } }));
    return;
  }

  if (path === '/status/sessions') {
    res.writeHead(200, { 'Content-Type': 'application/json' });
    res.end(JSON.stringify({ MediaContainer: { Metadata: [] } }));
    return;
  }

  // Default 404
  res.writeHead(404, { 'Content-Type': 'application/json' });
  res.end(JSON.stringify({ error: 'Not found' }));
});

server.listen(32400, '0.0.0.0', () => {
  console.log('Mock Plex server listening on port 32400');
});