// The moves of one that has a throne in the cats' base and can leave it to fight. Whoever seats it (CatFort) and walks it down
// (Duel) moves its figure; heights are over the ground, in the world. hall: how big the base stands (CatFort.Scale).
interface IEnthroned
{
    float Pace { get; }      // on foot, world units a second
    void Sit();
    void Rise();
    // So long after it rose: how high it stands, and how far it has come from the middle of the seat.
    (float high, float ahead) Down(float t, float hall);
}
