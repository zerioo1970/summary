for u in /api/products /api/products/2 /api/products/99 /api/products/abc; do echo "### curl -i $u"; curl -s -i http://localhost:5080$u; echo; echo; done
echo "### -X POST"; curl -s -i -X POST http://localhost:5080/api/products; echo
