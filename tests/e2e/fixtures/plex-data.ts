export type Library = {
  key: string;
  title: string;
  type: 'show' | 'movie';
  agent: string;
  seriesCount: number;
};

export type Series = {
  ratingKey: string;
  title: string;
  libraryKey: string;
  thumb: string;
  genre: string;
};

export type Episode = {
  ratingKey: string;
  parentRatingKey: string;
  title: string;
  parentIndex: number;
  index: number;
  thumb: string;
};

export const plexFixtures = {
  libraries: [
    { key: '1', title: 'TV Shows', type: 'show' as const, agent: 'tv.plex.agents.series', seriesCount: 15 },
    { key: '2', title: 'Anime', type: 'show' as const, agent: 'tv.plex.agents.anime', seriesCount: 8 },
  ],

  series: [
    { ratingKey: '100', title: 'Breaking Bad', libraryKey: '1', thumb: '/library/metadata/100/thumb', genre: 'Drama' },
    { ratingKey: '101', title: 'The Office', libraryKey: '1', thumb: '/library/metadata/101/thumb', genre: 'Comedy' },
    { ratingKey: '102', title: 'Stranger Things', libraryKey: '1', thumb: '/library/metadata/102/thumb', genre: 'Sci-Fi' },
    { ratingKey: '103', title: 'The Mandalorian', libraryKey: '1', thumb: '/library/metadata/103/thumb', genre: 'Action' },
    { ratingKey: '104', title: 'Friends', libraryKey: '1', thumb: '/library/metadata/104/thumb', genre: 'Comedy' },
    { ratingKey: '105', title: 'Game of Thrones', libraryKey: '1', thumb: '/library/metadata/105/thumb', genre: 'Fantasy' },
    { ratingKey: '106', title: 'The Witcher', libraryKey: '1', thumb: '/library/metadata/106/thumb', genre: 'Fantasy' },
    { ratingKey: '107', title: 'Better Call Saul', libraryKey: '1', thumb: '/library/metadata/107/thumb', genre: 'Drama' },
    { ratingKey: '108', title: 'The Crown', libraryKey: '1', thumb: '/library/metadata/108/thumb', genre: 'Drama' },
    { ratingKey: '109', title: 'Ozark', libraryKey: '1', thumb: '/library/metadata/109/thumb', genre: 'Drama' },
    { ratingKey: '110', title: 'Narcos', libraryKey: '1', thumb: '/library/metadata/110/thumb', genre: 'Crime' },
    { ratingKey: '111', title: 'Dark', libraryKey: '1', thumb: '/library/metadata/111/thumb', genre: 'Sci-Fi' },
    { ratingKey: '112', title: 'The Boys', libraryKey: '1', thumb: '/library/metadata/112/thumb', genre: 'Action' },
    { ratingKey: '113', title: 'Succession', libraryKey: '1', thumb: '/library/metadata/113/thumb', genre: 'Drama' },
    { ratingKey: '114', title: 'Euphoria', libraryKey: '1', thumb: '/library/metadata/114/thumb', genre: 'Drama' },
    { ratingKey: '115', title: 'Ted Lasso', libraryKey: '1', thumb: '/library/metadata/115/thumb', genre: 'Comedy' },
    { ratingKey: '116', title: 'Mandalorian', libraryKey: '1', thumb: '/library/metadata/116/thumb', genre: 'Action' },
    { ratingKey: '117', title: 'Loki', libraryKey: '1', thumb: '/library/metadata/117/thumb', genre: 'Sci-Fi' },
    { ratingKey: '118', title: 'WandaVision', libraryKey: '1', thumb: '/library/metadata/118/thumb', genre: 'Sci-Fi' },
    { ratingKey: '119', title: 'The Falcon', libraryKey: '1', thumb: '/library/metadata/119/thumb', genre: 'Action' },
    { ratingKey: '120', title: 'Hawkeye', libraryKey: '1', thumb: '/library/metadata/120/thumb', genre: 'Action' },
    { ratingKey: '121', title: 'Moon Knight', libraryKey: '1', thumb: '/library/metadata/121/thumb', genre: 'Action' },
    { ratingKey: '122', title: 'She-Hulk', libraryKey: '1', thumb: '/library/metadata/122/thumb', genre: 'Comedy' },

    { ratingKey: '200', title: 'Attack on Titan', libraryKey: '2', thumb: '/library/metadata/200/thumb', genre: 'Action' },
    { ratingKey: '201', title: 'Naruto', libraryKey: '2', thumb: '/library/metadata/201/thumb', genre: 'Action' },
    { ratingKey: '202', title: 'One Piece', libraryKey: '2', thumb: '/library/metadata/202/thumb', genre: 'Adventure' },
    { ratingKey: '203', title: 'Demon Slayer', libraryKey: '2', thumb: '/library/metadata/203/thumb', genre: 'Action' },
    { ratingKey: '204', title: 'Jujutsu Kaisen', libraryKey: '2', thumb: '/library/metadata/204/thumb', genre: 'Action' },
    { ratingKey: '205', title: 'Chainsaw Man', libraryKey: '2', thumb: '/library/metadata/205/thumb', genre: 'Action' },
    { ratingKey: '206', title: 'Spy x Family', libraryKey: '2', thumb: '/library/metadata/206/thumb', genre: 'Comedy' },
    { ratingKey: '207', title: 'My Hero Academia', libraryKey: '2', thumb: '/library/metadata/207/thumb', genre: 'Action' },
  ],

  episodes: [
    // Breaking Bad (100)
    { ratingKey: '1000', parentRatingKey: '100', title: 'Pilot', parentIndex: 1, index: 1, thumb: '/library/metadata/1000/thumb' },
    { ratingKey: '1001', parentRatingKey: '100', title: "Cat's in the Bag...", parentIndex: 1, index: 2, thumb: '/library/metadata/1001/thumb' },
    { ratingKey: '1002', parentRatingKey: '100', title: '...And the Bag\'s in the River', parentIndex: 1, index: 3, thumb: '/library/metadata/1002/thumb' },
    { ratingKey: '1003', parentRatingKey: '100', title: 'Cancer Man', parentIndex: 1, index: 4, thumb: '/library/metadata/1003/thumb' },
    { ratingKey: '1004', parentRatingKey: '100', title: 'Gray Matter', parentIndex: 1, index: 5, thumb: '/library/metadata/1004/thumb' },

    // The Office (101)
    { ratingKey: '1010', parentRatingKey: '101', title: 'Pilot', parentIndex: 1, index: 1, thumb: '/library/metadata/1010/thumb' },
    { ratingKey: '1011', parentRatingKey: '101', title: 'Diversity Day', parentIndex: 1, index: 2, thumb: '/library/metadata/1011/thumb' },
    { ratingKey: '1012', parentRatingKey: '101', title: 'Health Care', parentIndex: 1, index: 3, thumb: '/library/metadata/1012/thumb' },
    { ratingKey: '1013', parentRatingKey: '101', title: 'The Alliance', parentIndex: 1, index: 4, thumb: '/library/metadata/1013/thumb' },
    { ratingKey: '1014', parentRatingKey: '101', title: 'Basketball', parentIndex: 1, index: 5, thumb: '/library/metadata/1014/thumb' },

    // Stranger Things (102)
    { ratingKey: '1020', parentRatingKey: '102', title: 'Chapter One: The Vanishing of Will Byers', parentIndex: 1, index: 1, thumb: '/library/metadata/1020/thumb' },
    { ratingKey: '1021', parentRatingKey: '102', title: 'Chapter Two: The Weirdo on Maple Street', parentIndex: 1, index: 2, thumb: '/library/metadata/1021/thumb' },
    { ratingKey: '1022', parentRatingKey: '102', title: 'Chapter Three: Holly, Jolly', parentIndex: 1, index: 3, thumb: '/library/metadata/1022/thumb' },
    { ratingKey: '1023', parentRatingKey: '102', title: 'Chapter Four: The Body', parentIndex: 1, index: 4, thumb: '/library/metadata/1023/thumb' },
    { ratingKey: '1024', parentRatingKey: '102', title: 'Chapter Five: The Flea and the Acrobat', parentIndex: 1, index: 5, thumb: '/library/metadata/1024/thumb' },

    // Attack on Titan (200)
    { ratingKey: '2000', parentRatingKey: '200', title: 'To You, 2000 Years From Now', parentIndex: 1, index: 1, thumb: '/library/metadata/2000/thumb' },
    { ratingKey: '2001', parentRatingKey: '200', title: 'That Day', parentIndex: 1, index: 2, thumb: '/library/metadata/2001/thumb' },
    { ratingKey: '2002', parentRatingKey: '200', title: 'A Dim Light Amidst Despair', parentIndex: 1, index: 3, thumb: '/library/metadata/2002/thumb' },
    { ratingKey: '2003', parentRatingKey: '200', title: 'The World the Girl Saw', parentIndex: 1, index: 4, thumb: '/library/metadata/2003/thumb' },
    { ratingKey: '2004', parentRatingKey: '200', title: 'First Battle', parentIndex: 1, index: 5, thumb: '/library/metadata/2004/thumb' },
  ],
};