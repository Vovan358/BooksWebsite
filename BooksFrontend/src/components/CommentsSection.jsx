import { useEffect, useMemo, useState } from "react";
import { addComment, deleteComment, getComments, reportComment, voteComment } from "../api/api";
import { useAuth } from "../context/useAuth";
import { useProfile } from "../context/useProfile";
import { useToast } from "../context/useToast";
import Pagination from "./Pagination";
import CommentForm from "./CommentForm";
import CommentItem from "./CommentItem";

const COMMENT_PAGE_SIZE = 5;

function CommentsSection({ book, onChanged }) {
  const { user, openAuth } = useAuth();
  const { profile, isAdmin } = useProfile();
  const { showToast } = useToast();
  const [offline, setOffline] = useState(false);
  const [comments, setComments] = useState([]);
  const [sortBy, setSortBy] = useState("newFirst");
  const [selectedPage, setPage] = useState(null);

  useEffect(() => {
    const load = async () => {
      const data = await getComments(book.id);
      setOffline(false);
      setComments(data);
    };

    load().catch(() => setOffline(true));
  }, [book.id, user]);

  const handleAdd = async (newComment) => {
    try {
      const saved = await addComment(newComment);
      setComments((prev) => [...prev, saved]);
      setPage(1);
      showToast("Отзыв оставлен!");
      onChanged?.();
    } catch (error) {
      showToast(error.message, "error");
    }
  };

  const replaceComment = (updatedComment) => {
    setComments((prev) =>
      prev.map((comment) =>
        comment.id === updatedComment.id ? updatedComment : comment
      )
    );
  };

  const handleVote = async (commentId, value) => {
    if (!user) {
      openAuth();
      return;
    }

    const updated = await voteComment(commentId, value);
    replaceComment(updated);
  };

  const handleReport = async (commentId) => {
    if (!user) {
      openAuth();
      return;
    }

    const updated = await reportComment(commentId);
    replaceComment(updated);
    showToast("Жалоба отправлена.");
  };

  const handleDelete = async (commentId) => {
    await deleteComment(commentId);
    setComments((prev) => prev.filter((comment) => comment.id !== commentId));
    showToast("Комментарий удалён.");
    onChanged?.();
  };

  const averageRating =
    comments.length === 0
      ? 0
      : comments.reduce((sum, comment) => sum + comment.rating, 0) /
        comments.length;

  const sortedComments = useMemo(() => {
    const sorted = [...comments];

    sorted.sort((a, b) => {
      switch (sortBy) {
        case "angryFirst":
          return a.rating - b.rating;
        case "praiseFirst":
          return b.rating - a.rating;
        case "popularFirst":
          return (b.score || 0) - (a.score || 0);
        case "unpopularFirst":
          return (a.score || 0) - (b.score || 0);
        case "oldFirst":
          return new Date(a.createdAt || 0) - new Date(b.createdAt || 0);
        case "shortFirst":
          return (a.text || "").length - (b.text || "").length;
        case "longFirst":
          return (b.text || "").length - (a.text || "").length;
        case "newFirst":
        default:
          return new Date(b.createdAt || 0) - new Date(a.createdAt || 0);
      }
    });

    return sorted;
  }, [comments, sortBy]);

  const totalPages = Math.max(1, Math.ceil(sortedComments.length / COMMENT_PAGE_SIZE));
  const targetId = Number(window.location.hash.replace("#comment-", ""));
  const index = sortedComments.findIndex(comment => comment.id === targetId);
  const targetPage = index < 0 ? 1 : Math.floor(index / COMMENT_PAGE_SIZE) + 1;
  const page = Math.min(totalPages, selectedPage ?? targetPage);

  const visibleComments = sortedComments.slice(
    (page - 1) * COMMENT_PAGE_SIZE,
    page * COMMENT_PAGE_SIZE
  );
  useEffect(() => {
    if (!window.location.hash || visibleComments.length === 0) return;
    window.setTimeout(() => {
      const target = document.getElementById(window.location.hash.slice(1));
      target?.scrollIntoView({ behavior: "smooth", block: "center" });
    }, 0);
  }, [page, visibleComments]);
  const hasReviewed = Boolean(
    profile?.userId && comments.some((comment) => comment.userId === profile.userId)
  );

  if (offline) return <section className="review-section">Отзывы временно недоступны</section>;
  return (
    <section className="review-section">
      <div className="page-title-row">
        <div>
          <h1>Отзывы ({comments.length})</h1>
          <p className="page-subtitle">
            Средняя оценка: {comments.length ? averageRating.toFixed(1) + "/10" : "—"}
          </p>
        </div>
      </div>

      <CommentForm book={book} hasReviewed={hasReviewed} onAdd={handleAdd} />

      {comments.length === 0 ? (
        <div className="empty-state">Пока нет отзывов.</div>
      ) : (
        <>
          <div className="review-toolbar">
            <select
              style = {{marginTop: 30, marginBottom: 10}}
              className="select-input"
              value={sortBy}
              onChange={(event) => { setPage(1); setSortBy(event.target.value); }}
            >
              <option value="newFirst">Сначала новые</option>
              <option value="oldFirst">Сначала старые</option>
              <option value="angryFirst">Сначала гневные</option>
              <option value="praiseFirst">Сначала хвалебные</option>
              <option value="popularFirst">Сначала популярные</option>
              <option value="unpopularFirst">Сначала непопулярные</option>
              <option value="shortFirst">Сначала короткие</option>
              <option value="longFirst">Сначала длинные</option>
            </select>
          </div>
          <div className="review-list">
            {visibleComments.map((comment) => (
              <CommentItem
                key={comment.id}
                comment={comment}
                canDelete={isAdmin}
                onDelete={(...args) => handleDelete(...args).catch(error => showToast(error.message, "error"))}
                onReport={(...args) => handleReport(...args).catch(error => showToast(error.message, "error"))}
                onVote={(...args) => handleVote(...args).catch(error => showToast(error.message, "error"))}
              />
            ))}
          </div>
          <Pagination
            page={page}
            totalPages={totalPages}
            totalItems={sortedComments.length}
            pageSize={COMMENT_PAGE_SIZE}
            onPageChange={setPage}
          />
        </>
      )}
    </section>
  );
}

export default CommentsSection;
