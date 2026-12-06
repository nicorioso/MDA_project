import { get, type Character } from "../api";
import { CharacterList } from "../story";

export default async function CharactersPage() {
  const characters = await get<Character[]>("/characters");
  return (
    <>
      <h1>Personajes</h1>
      <CharacterList characters={characters} />
    </>
  );
}
