"""Generator contract tests for the applying owner. No Unity or project-source writes."""
import csv,importlib.util,json,sys,tempfile,unittest
from pathlib import Path

folder=Path(__file__).resolve().parents[1]
spec=importlib.util.spec_from_file_location('rule_sync_contract_under_test',folder/'sync_rule_data.py')
sync=importlib.util.module_from_spec(spec);sys.modules[spec.name]=sync;spec.loader.exec_module(sync)

class ReworkGeneratorContractTests(unittest.TestCase):
    def primary(self):
        with (folder/'inputs/augment-rework-2026-10-29.csv').open(encoding='utf-8-sig',newline='') as stream:return list(csv.DictReader(stream))
    def write_primary(self,path,rows):
        with path.open('w',encoding='utf-8',newline='') as stream:
            writer=csv.DictWriter(stream,fieldnames=sync.CSV_COLUMNS,lineterminator='\n');writer.writeheader();writer.writerows(rows)
    def test_changed_primary_values_generate_exact_independent_ratios(self):
        rows=self.primary()
        for row in rows:
            if row['RuleId']=='23':row['EffectValue']='0.75'
            if row['RuleId']=='26':row['EffectValue']='0.10'
            if row['RuleId']=='55':row['EffectValue']='0.20'
        with tempfile.TemporaryDirectory() as temporary:
            path=Path(temporary)/'primary.csv';self.write_primary(path,rows)
            generated=sync.generate_extra_tuning(folder/'inputs/augment-rework-extra-tuning-2026-10-29.csv',path)
        self.assertIn('SaleRate = new ExactRational(3, 4)',generated)
        self.assertIn('GrowthDiscount = new ExactRational(1, 10)',generated)
        self.assertIn('CouponDiscount = new ExactRational(1, 5)',generated)
        # Applying-owner C# test uses these independent goldens: sale1000->750, cost1000*.90*.80->720.
    def test_additional_five_match_input_changes_generated_source_and_fingerprint(self):
        original=sync.generate_extra_tuning(folder/'inputs/augment-rework-extra-tuning-2026-10-29.csv')
        with tempfile.TemporaryDirectory() as temporary:
            path=Path(temporary)/'extra.csv';path.write_text('RuleId,Parameter,Value,Meaning\n37,MatchFiveGainBonus,0.90,test\n',encoding='utf-8')
            generated=sync.generate_extra_tuning(path,folder/'inputs/augment-rework-2026-10-29.csv')
        self.assertIn('MatchFiveGainBonus = new ExactRational(9, 10)',generated);self.assertNotEqual(original,generated)
    def test_rework_may_not_change_metadata_identity(self):
        source=self.primary();broken=[dict(row) for row in source];broken[0]['IconId']='unapproved'
        with tempfile.TemporaryDirectory() as temporary:
            path=Path(temporary)/'bad.csv';self.write_primary(path,broken)
            with self.assertRaisesRegex(ValueError,'IconId'):sync.merge_rework(source,path)
    def test_known_contract_uses_typed_or_information_presentation(self):
        contract=json.loads((folder/'inputs/contract-72.json').read_text(encoding='utf-8'))
        self.assertEqual(len(contract),72)
        self.assertEqual(sum(row['presentation_mode']=='추가 표시 없음' for row in contract),31)
        generated=sync.generate_presentation_policy(contract)
        self.assertIn('ShouldSuppressGenericCombatTel',generated);self.assertIn('HasNoExtraPresentation',generated)

if __name__=='__main__':unittest.main()
