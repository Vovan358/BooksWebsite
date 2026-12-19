import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { getLeaderboard } from "../api/api";
import PageSkeleton from "../components/PageSkeleton";
import Pagination from "../components/Pagination";
import { useAuth } from "../context/useAuth";

const PAGE_SIZE = 10;

const labels = {
  booksBought: "Количество купленных книг",
  moneySpent: "Количество потраченных денег",
  commentsLeft: "Количество оставленных комментариев",
};

function formatRank(rank) {
  return rank > 0 ? `#${rank}` : "N/A";
}

function LeaderboardPage() {
  const { user, openAuth } = useAuth();
  const [sortBy, setSortBy] = useState("booksBought");
  const [page, setPage] = useState(1);
  const [data, setData] = useState(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    const load = async () => {
      setLoading(true);
      const result = await getLeaderboard(sortBy, page, PAGE_SIZE);
      setData(result);
      setLoading(false);
    };

    const update = () => load().catch(() => { setData(null); setLoading(false); });
    update();
    window.addEventListener("statistics:changed", update);
    return () => window.removeEventListener("statistics:changed", update);
  }, [sortBy, page, user]);

  const totalPages = Math.max(1, Math.ceil((data?.totalUsers || 0) / PAGE_SIZE));
  const valueKey =
    sortBy === "moneySpent"
      ? "moneySpent"
      : sortBy === "commentsLeft"
      ? "commentsLeft"
      : "booksBought";

  if (loading && !data) {
    return <PageSkeleton />;
  }

  if (!data) return <main className="page-shell">Рейтинг временно недоступен.</main>;
  return (
    <main className="page-shell split-layout">
      <aside className="panel">
        <h2>{user || "Гость"}</h2>
        {data?.currentUserRanks ? (
          <div className="stat-grid leaderboard-rank-grid">
            <div className="stat-tile">
              <span className="stat-value">{formatRank(data.currentUserRanks.booksBoughtRank)}</span>
              <span className="stat-label">Место по купленным книгам</span>
            </div>
            <div className="stat-tile">
              <span className="stat-value">{formatRank(data.currentUserRanks.moneySpentRank)}</span>
              <span className="stat-label">Место по потраченным деньгам</span>
            </div>
            <div className="stat-tile">
              <span className="stat-value">{formatRank(data.currentUserRanks.commentsLeftRank)}</span>
              <span className="stat-label">Место по оставленным отзывам</span>
            </div>
          </div>
        ) : (
          <div className="inline-auth-prompt">
            <button className="btn btn-success" onClick={openAuth}>
              Войдите
            </button>
            <span>чтобы увидеть свои места.</span>
          </div>
        )}
      </aside>

      <section>
        <div className="page-title-row">
          <div>
            <h1>Покупатели</h1>
            <p className="page-subtitle">Рейтинг пользователей маркетплейса.</p>
          </div>
          <select
            className="select-input"
            value={sortBy}
            onChange={(e) => {
              setSortBy(e.target.value);
              setPage(1);
            }}
          >
            <option value="booksBought">Книги</option>
            <option value="moneySpent">Деньги</option>
            <option value="commentsLeft">Отзывы</option>
          </select>
        </div>

        <div className="panel">
          <table className="data-table">
            <thead>
              <tr>
                <th>№</th>
                <th>Покупатель</th>
                <th>{labels[sortBy]}</th>
              </tr>
            </thead>
            <tbody>
              {(data?.rows || []).map((row) => (
                <tr key={row.userId}>
                  <td>{row.rank}</td>
                  <td>
                    <Link
                      className="review-author-link"
                      to={`/users/${row.userId}`}
                      state={{ username: row.username }}
                    >
                      {row.username}
                    </Link>
                  </td>
                  <td>
                    {row[valueKey]}
                    {sortBy === "moneySpent" ? " ₽" : ""}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
          <Pagination
            page={page}
            totalPages={totalPages}
            totalItems={data?.totalUsers || 0}
            pageSize={PAGE_SIZE}
            onPageChange={setPage}
          />
        </div>
      </section>
    </main>
  );
}

export default LeaderboardPage;
