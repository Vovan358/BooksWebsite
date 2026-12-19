import request from "./client";

const query = params => "?" + new URLSearchParams(Object.entries(params)
  .filter(([, value]) => value != null && value !== "")).toString();
const send = (url, method, data, guest = false) =>
  request(url, { method, body: JSON.stringify(data), guest });

function bookView({ book, social, available, socialAvailable, soldCount = 0 }) {
  return {
    ...book, soldCount, available: !book.isHidden && (available ?? book.stock > 0),
    socialAvailable: socialAvailable ?? Boolean(social),
    averageRating: social?.averageRating ?? null,
    commentsNumber: social?.commentsCount ?? 0,
    favoritesCount: social?.favoritesCount ?? 0,
  };
}

export const getBooks = async () => (await request("/books", { guest: true })).map(bookView);
export const getBook = async id => bookView(await request("/books/" + id, { guest: true }));
export const getComments = id => request("/books/" + id + "/reviews");

async function watchEvent(id) {
  const token = localStorage.getItem("token");
  const start = Date.now();
  let notified = false;
  while (id && token && localStorage.getItem("token") === token) {
    if (!document.hidden) {
      try {
        const { processed } = await request("/statistics/events/" + id);
        if (processed) {
          window.dispatchEvent(new Event("statistics:changed"));
          return;
        }
      } catch (error) {
        if (error.status === 401) return;
      }
    }
    const delayed = Date.now() - start > 30000;
    if (delayed && !notified) {
      window.dispatchEvent(new Event("statistics:delayed"));
      notified = true;
    }
    await new Promise(resolve => setTimeout(resolve, delayed || document.hidden ? 5000 : 500));
  }
}
function track(result) {
  for (const id of result?.eventIds ?? [result?.statisticsEventId]) if (id) void watchEvent(id);
  return result;
}
export const addComment = async input => track(await send("/reviews", "POST", input)).review;
export const voteComment = (id, value) => send("/reviews/" + id + "/vote", "POST", { value });
export const reportComment = id => send("/reviews/" + id + "/report", "POST");
export const deleteComment = id => send("/reviews/" + id, "DELETE").then(track);

export const loginRequest = (username, password) => send("/auth/login","POST",{ username, password },true);
export const registerRequest = (username, password) => send("/auth/register","POST",{ username, password },true);
export const deleteAccount = () => send("/profile","DELETE");
export const deleteUser = id => send("/admin/users/" + id,"DELETE");
export const getMyProfile = () => request("/profile");
export const updateMyProfile = profile => send("/profile","PUT",profile);
export const getMyStats = () => request("/statistics/mine");
export const getMyOrders = () => request("/orders/mine");

export async function createOrder(items, { deliveryAddress }) {
  const key = "books:pending:" + localStorage.getItem("username");
  const content = JSON.stringify({ items, deliveryAddress });
  const fingerprint = Array.from(new Uint8Array(await crypto.subtle.digest("SHA-256", new TextEncoder().encode(content)))).join("-");
  const previous = JSON.parse(sessionStorage.getItem(key) || "null");
  const idempotencyKey = previous?.fingerprint === fingerprint ? previous.idempotencyKey : crypto.randomUUID();
  sessionStorage.setItem(key, JSON.stringify({ idempotencyKey, fingerprint }));
  try {
    const order = await send("/orders","POST",{ items, deliveryAddress, idempotencyKey });
    sessionStorage.removeItem(key);
    return track(order);
  } catch (error) {
    if (error.status >= 400 && error.status < 500) sessionStorage.removeItem(key);
    throw error;
  }
}
export const placeOrder = createOrder;
export async function getLeaderboard(sortBy="booksBought", page=1, pageSize=10) {
  const result = await request("/leaderboard" + query({ sortBy, pageNumber: page, pageSize }));
  return { ...result, rows: result.rows.items, totalUsers: result.rows.totalItems };
}
export async function getPublicUserProfile(id) {
  const path = "/users/" + id + "/";
  const profile = await request(path + "profile");
  const section = async name => {
    try { return await request(path + name); }
    catch (error) { return error.status === 403 ? null : undefined; }
  };
  const [stats, favorites, orders] = await Promise.all(["statistics","favorites","orders"].map(section));
  return { ...profile, stats, favoriteBooks: favorites?.map(bookView) ?? [], orders: orders ?? [],
    canViewStats: stats != null, canViewFavorites: favorites != null, canViewOrderHistory: orders != null,
    statsOffline: stats === undefined, favoritesOffline: favorites === undefined, ordersOffline: orders === undefined };
}
export const getFavorites = async () => (await request("/favorites")).map(bookView);
export const addFavorite = id => send("/favorites/" + id,"PUT");
export const removeFavorite = id => send("/favorites/" + id,"DELETE");
export const getAdminDashboard = () => request("/admin/statistics");

async function list(path, { page=1, pageSize=10, direction="desc", ...filters }={}, convert=x=>x) {
  const data = await request("/admin/" + path + query({ ...filters, pageNumber: page, pageSize, descending: direction === "desc" }));
  return { ...data, page: data.pageNumber, totalPages: Math.max(1, Math.ceil(data.totalItems / data.pageSize)),
    items: data.items.map(convert) };
}
export const getAdminUsers = q => list("users", q, u=>({ ...u, id:u.userId }));
export const getAdminOrders = q => list("orders", q, o=>({ ...o, books:o.items }));
export const getAdminComments = q => list("reviews",q,({review:r,bookTitle})=>({
  ...r, username:r.author, bookName:bookTitle, hasReports:r.reportsCount>0, description:r.text, commentRating:r.score,
}));
export const getAdminBooks = q => list("books",q,item=>{
  const book=bookView(item);
  return { ...book, bookName:book.title, rating:book.averageRating, orders:book.soldCount };
});
export const deleteAdminComment = id => send("/admin/reviews/"+id,"DELETE").then(track);
function bookInput(book) {
  return { title:book.title, author:book.author, price:Number(book.price), stock:Number(book.stock),
    description:book.description ?? "", imageUrl:book.imageUrl ?? "", isHidden:Boolean(book.isHidden), rowVersion:book.rowVersion };
}
export const createAdminBook = book => send("/admin/books","POST",bookInput(book));
export const updateAdminBook = (id, book) => send("/admin/books/"+id,"PUT",bookInput(book));
export const deleteAdminBook = (id, version) => send("/admin/books/"+id+query({version}),"DELETE");
export const setAdminBookHidden = (id, hidden, version) => send("/admin/books/"+id+"/visibility"+query({hidden,version}),"PATCH");
export const clearAdminBookComments = id => send("/admin/books/"+id+"/reviews","DELETE").then(track);
