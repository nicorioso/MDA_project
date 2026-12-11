import Link from "next/link";
import { get, type Clipping } from "../../api";
import { NarrativeTime } from "../../story";

export default async function ClippingPage({ params }: { params: Promise<{ slug: string }> }) {
  const { slug } = await params;
  const clipping = await get<Clipping>(`/clippings/${encodeURIComponent(slug)}`);
  const paragraphs = clipping.text.split(/\r?\n\s*\r?\n/);
  const headline = clipping.postSlug === "biblioteca" ? paragraphs.shift() : undefined;
  return (
    <>
      <Link className="back" href={`/hilos/${clipping.postSlug}`}>Volver al hilo</Link>
      <h1>{clipping.title}</h1>
      <div className="panel clipping">
        <NarrativeTime value={clipping.narrativeDate} />
        {headline && <h2 className="prose">{headline}</h2>}
        {paragraphs.map((paragraph, index) => <p className="prose" key={index}>{paragraph}</p>)}
      </div>
    </>
  );
}
