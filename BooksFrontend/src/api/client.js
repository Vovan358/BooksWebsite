export const BASE_URL = "/api/v1";

export default async function request(url, { guest = false, ...options } = {}) {
  const token = !guest && localStorage.getItem("token");
  const headers = { ...options.headers };
  if (options.body) headers["Content-Type"] = "application/json";
  if (token) headers.Authorization = "Bearer " + token;
  const response = await fetch(BASE_URL + url, { ...options, headers });
  const data = await response.json().catch(() => null);
  if (response.status === 401 && token && token === localStorage.getItem("token")) {
    window.dispatchEvent(new CustomEvent("auth:unauthorized"));
    if (!options.method && /^(\/books|\/users|\/leaderboard)/.test(url)) {
      return request(url, { guest: true });
    }
  }
  if (!response.ok) {
    throw Object.assign(new Error(data?.message || "Сервис временно недоступен."), {
      status: response.status, code: data?.code,
    });
  }
  return data;
}
