import Link from "next/link";
import { get, type Thread } from "./api";
import { Post } from "./story";

export default async function Wall() {
  const threads = await get<Thread[]>("/wall");
  return (
    <>
      <h1>Muro</h1>
      {threads.length === 0 && <p className="panel">Todavía no hay publicaciones.</p>}
      {threads.map(thread => (
        <Post key={thread.slug} {...thread}>
          <p className="meta">
            {thread.likedBy && "1 Me gusta · "}
            <Link href={`/hilos/${thread.slug}`}>{thread.reply ? "1 respuesta" : "Ver hilo"}</Link>
          </p>
        </Post>
      ))}
    </>
  );
}
