import { useState } from "react";
import { useAuth } from "../context/AuthContext";

function CommentForm({ book, hasReviewed, onAdd }) {
  const [text, setText] = useState("");
  const [rating, setRating] = useState(5);
  const { user, openAuth } = useAuth();

  const handleSubmit = async (e) => {
    e.preventDefault();

    await onAdd({
      bookId: book.id,
      text,
      rating: Number(rating),
    });

    setText("");
    setRating(5);
  };

  if (!user) {
    return (
      <div className="inline-auth-prompt">
        <button className="btn btn-success" type="button" onClick={openAuth}>
          Войдите
        </button>
        <span>чтобы оставить отзыв.</span>
      </div>
    );
  }

  if (hasReviewed) {
    return (
      <div className="empty-state compact-empty">
        Вы уже оставили отзыв на эту книгу.
      </div>
    );
  }

  return (
    <form className="review-form" onSubmit={handleSubmit}>
      <textarea
        className="form-textarea"
        placeholder="Ваш отзыв"
        maxLength={1000}
        value={text}
        onChange={(e) => setText(e.target.value)}
        required
        rows={4}
      />
      <span className="muted">{text.length}/1000</span>
      <div className="rating-picker" aria-label="Оценка книги">
        {Array.from({ length: 10 }, (_, index) => index + 1).map((value) => (
          <button
            className={`rating-picker-button ${rating === value ? "is-active" : ""}`}
            key={value}
            onClick={() => setRating(value)}
            style={{ "--rating-index": value - 1 }}
            type="button"
          >
            {value}
          </button>
        ))}
      </div>
      <button className="btn btn-primary" type="submit">
        Оставить отзыв
      </button>
    </form>
  );
}

export default CommentForm;
