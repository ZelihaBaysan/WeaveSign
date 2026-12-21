import unittest
from pathlib import Path
import sys
import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from src.letter_pipeline import (
    is_dynamic_letter, normalize_sequence, predict_label,
    static_probabilities, load_dynamic_bundle, TARGETS
)

class LetterPipelineTests(unittest.TestCase):
    def test_turkish_routing(self):
        self.assertTrue(all(is_dynamic_letter(s) for s in "ĞİÖŞÜ"))
        self.assertFalse(any(is_dynamic_letter(s) for s in ["I", "Ç", "C", None, "Anne"]))

    def test_g_breve_variants_combined(self):
        self.assertEqual(predict_label([.37,.38,.25], ["Ğ_v1","Ğ_v2","İ"], .7)[:2], ("Ğ",.75))

    def test_reject_other_and_low_confidence(self):
        self.assertEqual(predict_label([.9,.1], ["DIGER","İ"], .7)[0], "RED")
        self.assertEqual(predict_label([.6,.4], ["Ö","Ü"], .7)[0], "RED")

    def test_static_aggregation(self):
        class Dummy:
            def predict_proba(self, x):
                self.size = len(x)
                return np.array([[.8,.2],[.4,.6]])
        model = Dummy()
        self.assertIsNone(static_probabilities(model, [None, np.zeros(126)]))
        result = static_probabilities(model, [np.ones(126), None, np.ones(126)*2])
        self.assertEqual(model.size, 2)
        np.testing.assert_allclose(result, [.6,.4])

    def test_missing_hands_preserved(self):
        self.assertFalse(normalize_sequence(np.zeros((30,126))).any())

    def test_missing_bundle_is_optional(self):
        import tempfile
        with tempfile.TemporaryDirectory() as directory:
            self.assertIsNone(load_dynamic_bundle(Path(directory), None))


class TrainedModelTests(unittest.TestCase):
    def test_static_mirror_invariant(self):
        from src.static_letter_v2 import PortableForest,mirror_hands
        path=Path(__file__).resolve().parents[1]/"models"/"alphabet_rf_v2.npz"
        if not path.exists(): self.skipTest("Optional trained RF absent")
        model=PortableForest(path)
        x=np.random.default_rng(7).normal(0,.3,(3,126)).astype(np.float32)
        p=model.predict_proba(x)
        self.assertEqual(p.shape,(3,24))
        np.testing.assert_allclose(p.sum(1),1.,atol=1e-5)
        np.testing.assert_allclose(p,model.predict_proba(mirror_hands(x)),atol=1e-6)

    def test_dynamic_portable_bundle(self):
        from src.letter_pipeline import dynamic_probabilities
        from src.dynamic_letter_v2 import mirror_raw
        path=Path(__file__).resolve().parents[1]/"models"/"dynamic_letters_gru_robust_v2.npz"
        if not path.exists(): self.skipTest("Optional trained GRU absent")
        model,labels,mean,std=load_dynamic_bundle(path.parent,None)
        x=np.random.default_rng(9).uniform(.1,.9,(30,126)).astype(np.float32)
        p=dynamic_probabilities(model,x,mean,std)
        self.assertEqual(len(p),6)
        self.assertAlmostEqual(float(p.sum()),1.,places=5)
        np.testing.assert_allclose(p,dynamic_probabilities(model,mirror_raw(x[None])[0],mean,std),atol=2e-5)

if __name__ == "__main__":
    unittest.main()
