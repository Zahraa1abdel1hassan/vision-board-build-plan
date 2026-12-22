// Keeps the browser on one origin, so cookies work without CORS.
export default {
  '/api': { target: process.env.API_URL ?? 'http://localhost:5114', secure: false },
};
