package main

import "fmt"

func tupleReturn() (a, b int, c int) {
	return 1, 2, 3
}

func testIn(a int, b []any) {
	fmt.Print(a, b[0], b[1])
}

func main() {
	testIn(1, tupleReturn());
}